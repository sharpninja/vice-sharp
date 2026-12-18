using Xunit;

// 2026-12-12, TR-LOCKSTEP-VSF-001/ac-03 and FR-SNP-002/ac-9.
// Native snapshot initialization reads process-wide ROM configuration. The XDG
// integration cases temporarily replace that same configuration, so these host
// integration collections must not overlap while exercising the real runtime.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
