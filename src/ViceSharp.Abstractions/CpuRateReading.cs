using System;
using System.Collections.Generic;

namespace ViceSharp.Abstractions;

/// <summary>
/// A measured per-CPU speed reading for the status surface: a CPU's label, its effective rate
/// (its own ExecutedCycles delta over wall time), and that as a percentage of its target clock.
/// One per CPU so the host and each peripheral CPU are listed distinctly.
/// </summary>
/// <remarks>2026-12-12: Declaration copied from IMachine.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public readonly record struct CpuRateReading(string Label, double EffectiveClockHz, double EffectiveClockPercent);
