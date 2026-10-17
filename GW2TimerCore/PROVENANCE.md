# Provenance of copied source

The two `.cs` files in this folder are **copies of audited, working source** from two of
the three existing GW2 timer projects. They are copied rather than rewritten so that
the combined app keeps the exact timer semantics that were verified in the Phase 1 audit.

Both originals are MIT licensed, Copyright (c) 2026 Delurn Cloud. The licence text is
reproduced verbatim at `../LICENSE`.

| File | Copied from | Original repo | Commit |
|---|---|---|---|
| `CountdownTimerState.cs` | `F:\GW2RTTFTimer\GW2TimerCore\CountdownTimerState.cs` | https://github.com/delurn-cloud/GW2RTTFTimer | `31ab919ea44c3765f2e3326c9307866619b19a81` |
| `JadeProtocolTimerState.cs` | `F:\GW2JadeProtocolTimer\Models\JadeProtocolTimerState.cs` | https://github.com/delurn-cloud/GW2JadeProtocolTimer | `a23f5d31433e05643fdd41bda3018d349b2f0420` |

## Hashes

Two different files are involved for each copy, so both hashes are recorded to avoid
confusion. **The "original" hash is what you get from the upstream repository. The
"as committed here" hash is of the modified file in this repository and will not
match upstream.**

| File | SHA-256 of ORIGINAL (upstream) | SHA-256 as committed here |
|---|---|---|
| `CountdownTimerState.cs` | `A3D7638FD32A4B0052039BF9930154189B343D2A093576D974F25C82A31CB94A` | `3F133A5D177DE39368D26ACA7F4C347F6068340EF11725E68EC6C88C2D49213C` |
| `JadeProtocolTimerState.cs` | `FF207EE3C1725C319C9018A9E1AEA82898FBE7D3A7D4D281AC15C7CABC602276` | `BE8DADB5668B53BBD66071672AD40FD540B8F763EFDA55894C3B3A5232F81FB2` |

## What was changed in the copies

Exactly two things, and nothing else:

1. **A provenance header comment** was prepended to each file. This is why the files in
   this repository are *not* byte-identical to the originals.
2. **`JadeProtocolTimerState.cs` only:** the `namespace` declaration was changed from
   `GW2JadeProtocolTimer.Models` to `GW2TimerCore` so the file can live in the shared
   class library.

Verified equivalence:

- `CountdownTimerState.cs`: everything from the `namespace` line to end-of-file is
  **byte-identical** to the original file.
- `JadeProtocolTimerState.cs`: everything from the `namespace` line to end-of-file is
  byte-identical to the original **once that single `namespace` line is reverted**.

So `CountdownTimerState.cs` is a verbatim code copy plus a header, while
`JadeProtocolTimerState.cs` is a verbatim code copy plus a header plus one changed
declaration line. No other character was altered in either file.

## Notes carried over from the audit

- `CountdownTimerState.cs` is vendored in more than one place: also at
  `F:\GW2BuffTimers\GW2TimerCore\` and, unrelated to this repository, at
  `F:\GW2TimerCore\`. The copies were compared line by line and differ only by a
  trailing newline; the RTTF copy was used as the source here.
- **Do not "clean up" either file.** In particular:
  - `CountdownTimerState` must keep deriving `Remaining()` from the absolute start time
    rather than decrementing per tick. That is what keeps Food/Utility/RTTF accurate
    across sleep/wake.
  - `JadeProtocolTimerState` **must** keep its accumulator model, because `AddTime()`
    adds to the *remaining* time. It also deliberately calls `Tick()` first so elapsed
    time is accounted for before time is added, and clamps with `Min(..., MaxDuration)`
    rather than rejecting the addition.