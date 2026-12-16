using System.Collections.Immutable;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using ViceSharp.Abstractions;
using ViceSharp.Core.Snapshots;
using ViceSharp.RomFetch;

namespace ViceSharp.Core;

// Analyzer repair context (2026-12-12): TR-LOCKSTEP-VSF-001 ac-03. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.
