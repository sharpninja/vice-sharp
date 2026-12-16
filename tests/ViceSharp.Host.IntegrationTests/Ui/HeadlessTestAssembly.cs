using Avalonia.Headless;

// 2026-12-13, FR-UISETTINGS-001/ac-01 and TEST-UISET-002/ac-inventory.
// Reuse the existing public headless application for the six integration-owned cases.
// The original unit-assembly registration remains unchanged for its other UI cases.
// 2026-12-13, FR-UISETTINGS-001/ac-01 and TEST-UISET-002/ac-inventory: use the original unit registration namespace Avalonia.Headless and the same existing headless application.
[assembly: AvaloniaTestApplication(typeof(ViceSharp.TestHarness.Ui.HeadlessTestApp))]
