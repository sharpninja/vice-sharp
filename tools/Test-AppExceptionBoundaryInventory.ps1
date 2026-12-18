<#
.SYNOPSIS
Verifies the explicit APP exception boundary inventory against source.
.DESCRIPTION
2026-11-26. TEST-APP-EXCEPTION-001/inventory-and-limitations and
TR-APP-EXCEPTION-001/inventory. Compares documented head and ownership anchors
with independently discovered production source signals. Uses the repository
SDK's Roslyn parser to discover implicit managed callback candidates.
Does not infer callback ownership or platform support from a matching anchor.
.PARAMETER RepositoryRoot
Root of the source checkout being audited.
.PARAMETER Discover
Print source anchors for diagnosis without accepting them into the inventory.
#>
[CmdletBinding()]
param(
    [string] $RepositoryRoot = (Join-Path $PSScriptRoot '..'),
    [switch] $Discover
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Compare-Inventory {
    param([string[]] $Expected, [string[]] $Actual)

    $expectedCounts = ($Expected | Group-Object -AsHashTable -AsString -CaseSensitive) ?? @{}
    $actualCounts = ($Actual | Group-Object -AsHashTable -AsString -CaseSensitive) ?? @{}
    $keys = @($expectedCounts.Keys) + @($actualCounts.Keys) | Sort-Object -CaseSensitive -Unique
    foreach ($key in $keys) {
        $expectedCount = @($expectedCounts[$key]).Where({ $_ }).Count
        $actualCount = @($actualCounts[$key]).Where({ $_ }).Count
        if ($expectedCount -ne $actualCount) {
            "$key | expected $expectedCount, found $actualCount"
        }
    }
}

$root = (Resolve-Path -LiteralPath $RepositoryRoot).Path
$source = Join-Path $root 'src'
$inventoryPath = Join-Path $root 'docs/receipts/app-exception/Boundary-Inventory.md'
$qualifiedCalls = '\b(?:AppExceptionBoundary\s*\.\s*Process|reporter|_exceptionReporter)\s*\.\s*' +
    '(?<method>Run|Recover|InstallProcessObservers|ObserveAsync|ObserveCallbackAsync|ObserveStoppedAsync|ReportTerminal|ReportStopped|ReportSecondary)' +
    '\s*\(\s*(?:"(?<label>[^"\r\n]+)")?'
$localCalls = '\b(?<method>ObserveDispatcher|FinishShutdown|ReportTerminal|RunOwnedFileTaskAsync|RunOwnedRailTaskAsync|RunOwnedHistoryAsync|RunOwnedMediaAsync|RunOwnedLibraryAsync)\s*\(\s*' +
    '(?:"(?<label>[^"\r\n]+)"|(?<label>AppExceptionBoundary\.Process|Dispatcher\.UIThread|_exceptionReporter))'
$explicitCalls = "$qualifiedCalls|$localCalls"
$events = '\b(?<event>UnhandledException|UnobservedTaskException|Exit)\s*(?<op>\+=|-=)'

function Import-SourceParser {
    Push-Location -LiteralPath $root
    try {
        $sdkVersion = & dotnet --version
        if ($LASTEXITCODE -ne 0) {
            throw 'Could not resolve the .NET SDK for the source-inventory parser.'
        }
        $pattern = '^' + [regex]::Escape($sdkVersion) + '\s+\[(.+)\]$'
        $sdk = @(dotnet --list-sdks | ForEach-Object {
            if ($_ -match $pattern) { Join-Path $Matches[1] $sdkVersion }
        })
        if ($sdk.Count -ne 1) {
            throw "Expected one path for SDK $sdkVersion and found $($sdk.Count)."
        }
        foreach ($assembly in 'Microsoft.CodeAnalysis.dll', 'Microsoft.CodeAnalysis.CSharp.dll') {
            Add-Type -Path (Join-Path $sdk[0] "Roslyn/bincore/$assembly")
        }
    }
    finally {
        Pop-Location
    }
}

function Get-CallbackOwnerName {
    param($Node)

    foreach ($parent in $Node.AncestorsAndSelf()) {
        if ($parent -is [Microsoft.CodeAnalysis.CSharp.Syntax.BaseMethodDeclarationSyntax] -and $parent.PSObject.Properties['Identifier']) {
            return $parent.Identifier.ValueText
        }
        if ($parent -is [Microsoft.CodeAnalysis.CSharp.Syntax.LocalFunctionStatementSyntax]) {
            return $parent.Identifier.ValueText
        }
    }
    '<initializer>'
}

function Find-CallbackAnchor {
    param([string] $Path, [string] $Content, $Tree, [System.Collections.Generic.HashSet[string]] $TaskNames)

    if (!$Tree -and $Content -notmatch '\b(?:async|DispatcherTimer|ContinueWith|StartNew|Task|Dispatcher)\b|_\s*=') {
        return
    }
    if (!$Tree) {
        $Tree = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($Content)
    }
    $nodes = $Tree.GetRoot().DescendantNodes()
    $methodNames = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    if ($null -ne $TaskNames) {
        foreach ($node in $nodes) {
            if ($node.Kind().ToString() -in 'MethodDeclaration', 'LocalFunctionStatement') {
                [void] $methodNames.Add($node.Identifier.ValueText)
            }
        }
    }
    foreach ($node in $nodes) {
        $signal = switch ($node.Kind().ToString()) {
            { $_ -in 'MethodDeclaration', 'LocalFunctionStatement' } {
                if ($node.ReturnType.ToString() -ceq 'void' -and 'async' -cin @($node.Modifiers | ForEach-Object ValueText)) {
                    'async-void'
                }
            }
            'AddAssignmentExpression' {
                if ($node.Right -is [Microsoft.CodeAnalysis.CSharp.Syntax.AnonymousFunctionExpressionSyntax] -and
                    $node.Right.AsyncKeyword.ValueText -ceq 'async') {
                    "async-event:$($node.Left)"
                }
                elseif ($null -ne $TaskNames -and
                    ($node.Right.Kind().ToString() -eq 'SimpleMemberAccessExpression' -or
                    ($node.Right.Kind().ToString() -eq 'IdentifierName' -and $methodNames.Contains($node.Right.Identifier.ValueText)))) {
                    "named-event:$($node.Left)=$($node.Right)"
                }
            }
            'ObjectCreationExpression' {
                if ($node.Type.ToString() -cmatch '(^|[.:])DispatcherTimer$') {
                    if ($node.Parent -is [Microsoft.CodeAnalysis.CSharp.Syntax.AssignmentExpressionSyntax]) {
                        "dispatcher-timer:$($node.Parent.Left)"
                    }
                    else {
                        'dispatcher-timer'
                    }
                }
            }
            'SimpleAssignmentExpression' {
                $call = $node.Right
                $receiver = ''
                if ($null -ne $TaskNames -and $call -is [Microsoft.CodeAnalysis.CSharp.Syntax.ConditionalAccessExpressionSyntax]) {
                    $receiver = "$($call.Expression)?"
                    $call = $call.WhenNotNull
                }
                if ($node.Left.ToString() -ceq '_' -and $call -is [Microsoft.CodeAnalysis.CSharp.Syntax.InvocationExpressionSyntax]) {
                    $callee = "$receiver$($call.Expression)"
                    if ($callee -cmatch '\b\w+Async$') { "discard:$($callee -replace '\s','')" }
                    elseif ($TaskNames -and $TaskNames.Contains((Get-InvokedName $call))) {
                        "discard-task:$($callee -replace '\s','')"
                    }
                }
            }
            'InvocationExpression' {
                $expression = $node.Expression.ToString()
                if ($expression -cmatch '(?:^|[.:])Task\s*\.\s*(?:Run|Factory\s*\.\s*StartNew)$' -or
                    $expression -cmatch '(?:^|[.:])Dispatcher\s*\.\s*UIThread\s*\.\s*(?:Post|InvokeAsync)$' -or
                    $expression -cmatch '\.\s*ContinueWith$') {
                    "schedule:$($expression -replace '\s','')"
                }
                elseif ($null -ne $TaskNames -and
                    ($expression -cmatch '\b\w+Async$' -or $TaskNames.Contains((Get-InvokedName $node)))) {
                    $owner = $node.Parent
                    if ($owner -is [Microsoft.CodeAnalysis.CSharp.Syntax.ConditionalAccessExpressionSyntax] -and
                        $owner.WhenNotNull -eq $node) {
                        $expression = "$($owner.Expression)?$expression"
                        $owner = $owner.Parent
                    }
                    if ($owner -is [Microsoft.CodeAnalysis.CSharp.Syntax.ExpressionStatementSyntax] -or
                        ($owner -is [Microsoft.CodeAnalysis.CSharp.Syntax.ArrowExpressionClauseSyntax] -and
                        $owner.Parent -is [Microsoft.CodeAnalysis.CSharp.Syntax.MethodDeclarationSyntax] -and
                        $owner.Parent.ReturnType.ToString() -ceq 'void')) {
                        "bare-task:$($expression -replace '\s','')"
                    }
                }
            }
        }
        if ($signal) {
            "$Path | Callback:$(Get-CallbackOwnerName $node):$signal"
        }
    }
}

function Get-InvokedName {
    param($Invocation)
    $expression = $Invocation.Expression
    if ($expression -is [Microsoft.CodeAnalysis.CSharp.Syntax.MemberAccessExpressionSyntax] -or
        $expression -is [Microsoft.CodeAnalysis.CSharp.Syntax.MemberBindingExpressionSyntax]) {
        $expression = $expression.Name
    }
    if ($expression -is [Microsoft.CodeAnalysis.CSharp.Syntax.SimpleNameSyntax]) {
        return $expression.Identifier.ValueText
    }
    ''
}

function Find-TaskDeclaration {
    param($Tree)
    foreach ($node in $Tree.GetRoot().DescendantNodes()) {
        if ($node.Kind().ToString() -in 'MethodDeclaration', 'LocalFunctionStatement' -and
            $node.ReturnType.ToString() -cmatch '^(?:(?:global::)?System\.Threading\.Tasks\.)?(?:ValueTask|Task)(?:\s*<|$)') {
            $node.Identifier.ValueText
        }
    }
}

function Find-MarkupCallbackAnchor {
    param([string] $Path, [string] $Content, [System.Collections.Generic.HashSet[string]] $HandlerNames)

    [xml] $markup = $Content
    foreach ($element in $markup.SelectNodes('//*')) {
        foreach ($attribute in $element.Attributes) {
            if (!$attribute.NamespaceURI -and $attribute.Value -cmatch '^[A-Za-z_]\w*$' -and
                $HandlerNames.Contains($attribute.Value)) {
                "$Path | MarkupCallback:$($element.LocalName).$($attribute.LocalName)=$($attribute.Value)"
            }
        }
    }
}

function Find-SourceAnchor {
    param([string] $Path, [string] $Content)

    $contentWithoutComments = $Content -replace '(?m)^\s*//[^\r\n]*', ''
    foreach ($hit in [regex]::Matches($contentWithoutComments, $explicitCalls)) {
        $method = $hit.Groups['method'].Value
        $label = $hit.Groups['label'].Value
        if ($label) {
            "$Path | $($method):$label"
        }
        else {
            "$Path | $method"
        }
    }
    foreach ($hit in [regex]::Matches($contentWithoutComments, $events)) {
        "$Path | $($hit.Groups['event'].Value)$($hit.Groups['op'].Value)"
    }
    foreach ($hit in [regex]::Matches($contentWithoutComments, '\bnew\s+(?:System\.Threading\.)?Thread\s*\(')) {
        "$Path | new Thread"
    }
}

$probePath = 'src/Probe/Program.cs'
Import-SourceParser
$probe = "$probePath | Run:probe"
$stale = "$probePath | Run:removed"
$detected = @(Find-SourceAnchor -Path $probePath -Content 'AppExceptionBoundary.Process.Run("probe", Start);')
$matching = @(Compare-Inventory -Expected @($probe) -Actual $detected)
$omitted = @(Compare-Inventory -Expected @() -Actual $detected)
$obsolete = @(Compare-Inventory -Expected @($probe, $stale) -Actual $detected)
if ($matching.Count -ne 0 -or
    $omitted.Count -ne 1 -or $omitted[0] -cne "$probe | expected 0, found 1" -or
    $obsolete.Count -ne 1 -or $obsolete[0] -cne "$stale | expected 1, found 0") {
    throw 'Inventory audit did not accept an exact match and reject both negative controls.'
}

$callbackProbe = @'
class Probe {
    async void Start() {
        // Task.Run(() => NoCallback());
        var text = "async void Fake() {}";
        ready.Click += async (_, _) => await Work();
        _ = Task.Run(Work);
        _ = WorkAsync();
        ready.Opened += OnOpened;
        StartRefresh();
        _ = StartRefresh();
        _ = view?.StartRefresh();
        await StartRefresh();
        position += offset;
    }
    Task StartRefresh() => Task.CompletedTask;
    void OnOpened(object sender, EventArgs args) { }
}
'@
$probeTree = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($callbackProbe)
$probeTaskNames = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
foreach ($name in Find-TaskDeclaration -Tree $probeTree) { [void] $probeTaskNames.Add($name) }
$callbackExpected = @(
    "$probePath | Callback:Start:async-void",
    "$probePath | Callback:Start:async-event:ready.Click",
    "$probePath | Callback:Start:schedule:Task.Run",
    "$probePath | Callback:Start:discard:WorkAsync",
    "$probePath | Callback:Start:named-event:ready.Opened=OnOpened",
    "$probePath | Callback:Start:bare-task:StartRefresh",
    "$probePath | Callback:Start:discard-task:StartRefresh",
    "$probePath | Callback:Start:discard-task:view?.StartRefresh"
)
$callbackActual = @(Find-CallbackAnchor -Path $probePath -Tree $probeTree -TaskNames $probeTaskNames)
$namedRemovedTree = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText(
    $callbackProbe.Replace('ready.Opened += OnOpened;', ''))
$namedRemoved = @(Find-CallbackAnchor -Path $probePath -Tree $namedRemovedTree -TaskNames $probeTaskNames)
$discardAnchor = "$probePath | Callback:Start:discard-task:StartRefresh"
$discardRemovedTree = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText(
    $callbackProbe.Replace('_ = StartRefresh();', ''))
$discardRemoved = @(Find-CallbackAnchor -Path $probePath -Tree $discardRemovedTree -TaskNames $probeTaskNames)
$missingDiscard = @(Compare-Inventory -Expected $callbackExpected -Actual $discardRemoved)
$unclassifiedDiscard = @(Compare-Inventory -Expected ($callbackExpected | Where-Object { $_ -cne $discardAnchor }) -Actual $callbackActual)
if (@(Compare-Inventory -Expected $callbackExpected -Actual $callbackActual).Count -or
    @(Compare-Inventory -Expected $callbackExpected -Actual $namedRemoved).Count -ne 1 -or
    @(Compare-Inventory -Expected ($callbackExpected | Where-Object { $_ -notlike '*named-event*' }) -Actual $callbackActual).Count -ne 1 -or
    @(Compare-Inventory -Expected ($callbackExpected | Where-Object { $_ -notlike '*bare-task*' }) -Actual $callbackActual).Count -ne 1 -or
    $missingDiscard.Count -ne 1 -or $missingDiscard[0] -cne "$discardAnchor | expected 1, found 0" -or
    $unclassifiedDiscard.Count -ne 1 -or $unclassifiedDiscard[0] -cne "$discardAnchor | expected 0, found 1" -or
    @(Compare-Inventory -Expected ($callbackExpected + "$probePath | Callback:Old:async-void") -Actual $callbackActual).Count -ne 1) {
    throw 'Callback discovery did not distinguish real syntax from comments, omissions, and stale rows.'
}

$markupPath = 'src/Probe/Window.axaml'
$probeHandlers = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
[void] $probeHandlers.Add('OnOpened')
$probeMarkup = '<Window Opened="OnOpened" Tag="{Binding OnOpened}"><!-- Opened="OnOpened" --></Window>'
$markupExpected = "$markupPath | MarkupCallback:Window.Opened=OnOpened"
$markupActual = @(Find-MarkupCallbackAnchor -Path $markupPath -Content $probeMarkup -HandlerNames $probeHandlers)
$markupRemoved = @(Find-MarkupCallbackAnchor -Path $markupPath -Content '<Window />' -HandlerNames $probeHandlers)
if (@(Compare-Inventory -Expected @($markupExpected) -Actual $markupActual).Count -or
    @(Compare-Inventory -Expected @() -Actual $markupActual).Count -ne 1 -or
    @(Compare-Inventory -Expected @($markupExpected) -Actual $markupRemoved).Count -ne 1) {
    throw 'Markup callback discovery failed to reject an unclassified callback or a removed binding.'
}

$desktopTaskNames = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
$desktopTrees = @{}
$sources = @(Get-ChildItem -LiteralPath $source -Recurse -File -Filter '*.cs' | Where-Object {
    $_.FullName.Replace('\', '/') -notmatch '/(?:obj|bin)/'
})
$desktopOptions = [Microsoft.CodeAnalysis.CSharp.CSharpParseOptions]::Default.WithPreprocessorSymbols(
    [string[]] @('TRACE', 'RELEASE', 'REMOTECONTROL'))
foreach ($file in $sources) {
    $path = [IO.Path]::GetRelativePath($root, $file.FullName).Replace('\', '/')
    $content = Get-Content -LiteralPath $file.FullName -Raw
    $isDesktop = $path -match '^src/ViceSharp\.(?:Avalonia|AdhocHelper)/'
    if ($isDesktop -or $content -cmatch '\b(?:ValueTask|Task)\b') {
        $tree = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($content, $desktopOptions)
        if ($isDesktop) { $desktopTrees[$path] = $tree }
        foreach ($name in Find-TaskDeclaration -Tree $tree) { [void] $desktopTaskNames.Add($name) }
    }
}

$anchors = @(
    foreach ($file in Get-ChildItem -LiteralPath $source -Recurse -File -Filter '*.csproj') {
        [xml] $project = Get-Content -LiteralPath $file.FullName -Raw
        $outputs = $project.SelectNodes('/Project/PropertyGroup/OutputType')
        foreach ($output in $outputs) {
            if ($output.InnerText -in 'Exe', 'WinExe') {
                $path = [IO.Path]::GetRelativePath($root, $file.FullName).Replace('\', '/')
                "$path | OutputType:$($output.InnerText)"
            }
        }
    }
    foreach ($file in $sources) {
        $path = [IO.Path]::GetRelativePath($root, $file.FullName).Replace('\', '/')
        $content = Get-Content -LiteralPath $file.FullName -Raw
        Find-SourceAnchor -Path $path -Content $content
        if ($desktopTrees.ContainsKey($path)) {
            Find-CallbackAnchor -Path $path -Tree $desktopTrees[$path] -TaskNames $desktopTaskNames
        }
        else {
            Find-CallbackAnchor -Path $path -Content $content
        }
    }
    foreach ($file in Get-ChildItem -LiteralPath $source -Recurse -File -Filter '*.axaml') {
        $path = [IO.Path]::GetRelativePath($root, $file.FullName).Replace('\', '/')
        $codeBehind = "$path.cs"
        if (!$desktopTrees.ContainsKey($codeBehind)) { continue }
        $handlerNames = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
        foreach ($node in $desktopTrees[$codeBehind].GetRoot().DescendantNodes()) {
            if ($node.Kind().ToString() -eq 'MethodDeclaration') {
                [void] $handlerNames.Add($node.Identifier.ValueText)
            }
        }
        Find-MarkupCallbackAnchor -Path $path -Content (Get-Content -LiteralPath $file.FullName -Raw) -HandlerNames $handlerNames
    }
)

if ($Discover) {
    $anchors | Sort-Object -CaseSensitive
    return
}

$documented = @(
    foreach ($line in Get-Content -LiteralPath $inventoryPath) {
        if ($line -match '^- \x60(?<anchor>src/[^\x60]+ \| [^\x60]+)\x60$') {
            $Matches['anchor']
        }
    }
)
if ($documented.Count -eq 0) {
    throw "No machine-checked source anchors in $inventoryPath."
}

$differences = @(Compare-Inventory -Expected $documented -Actual $anchors)
if ($differences.Count) {
    throw "Inventory mismatches: $([Environment]::NewLine)$($differences -join [Environment]::NewLine)"
}
"Matched $($anchors.Count) production source anchors. Explicit, named, markup, and task callback drift controls rejected."
