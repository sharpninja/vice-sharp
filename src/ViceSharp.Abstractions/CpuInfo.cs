using System;
using System.Collections.Generic;

namespace ViceSharp.Abstractions;

/// <summary>
/// One CPU's entry in a machine's per-CPU roster: a display label, that CPU's own
/// executed-cycle counter, and its clock rate (so a per-CPU speed = ExecutedCycles delta
/// over wall time ÷ ClockHz can be derived for the status surface).
/// </summary>
/// <remarks>2026-12-12: Declaration copied from IMachine.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public readonly record struct CpuInfo(string Label, long ExecutedCycles, long ClockHz);
