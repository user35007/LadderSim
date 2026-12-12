# Original LogixPro-500 — menu / UI ground truth

Extracted from the shipped original (`LPovl.exe`, version string
`Version: 1.87 .. (Nov/24/2012)`) by two independent routes:

1. **Process-memory string dump** — the binary is protector-packed on disk
   (REA/Ghidra sees only protector strings), so the decrypted VB6 string table
   was read out of the running process. Addresses cited are runtime addresses;
   the dump itself lives outside the repo (see `.reference/`, gitignored).
2. **Live dropdown captures** of the running original at its canonical window
   size, plus the bundled "Getting Started" documentation.

Designer-order string clusters give the menu tree; the live capture confirms
what is actually visible. Both routes agree.

## Menu bar (visible)

`File  Edit  Simulations  Settings  Comms  Help`

A seventh top-level menu `&Tools` exists in the string table
(`&Tools` -> `&Options...`, `&Database` -> ASCII Export/Import, Native Import,
Copy, Move, Delete) but is **not rendered** by the running build; the replica
matches the visible six.

## File

| item | accelerator (live capture) |
| --- | --- |
| `&New...` | Ctrl+N |
| `&Open...` | Ctrl+O |
| separator | |
| `&Save` | Ctrl+S |
| `Save &Rungs as Picture` | Ctrl+R |
| separator | |
| `&Print` | Ctrl+P |
| `E&xit` | |

Trial notes carried by the original itself: `File Save is not available in the
current Trial`, `Printing is not available in the current Trial`. The replica
is unrestricted by design.

## Edit

`&Copy`, `&Paste`, `Insert &Rung`, `Append &Rung`.
(Undo/Cut live elsewhere: rung popup + status-bar hints `Undo the last action`,
`Cut the selection and put it on the clipboard`, `Insert clipboard contents`.)

## Simulations

`Welcome to ProSim II`, the nine lab entries (I/O, Door, Silo, Traffic, Batch,
BCD I/O, Dual Compressor, Bottle Line, Elevator (4flr) Simulator), then
`&Reset Simulation`, `Reset &Timers and Counters`,
`Clear &All Data Files (Data Table)`.
Confirm dialogs in the original: `Reset All Timers and Counters?`,
`Clear All Data Table Files?`.

## Settings

`Enable &Sound`, `Enable &Merlin`, `Enable ScreenSaver`,
`&Fonts Size` -> submenu `...&condensed`, `...&small`, `...&regular`, `...&large`.

## Comms

`&Who is Active`, `Go &Online`, `&Download    (to PLC)`,
`&Mode` -> submenu `&Program`, `Test &Single`, `Test &Continuous`,
then `Clear &Fault`, `Clear Processor &Memory`.
`Go Offline` exists as a toolbar control (`cmdOfflineX`), not a menu item.

## Help

`&Calculator`, `&Student Exercises`, `&Online RSLogix Instruction Help`,
`&Rockwell RsLogix Instruction Help`, `&AB SLC Instruction Set Reference Manual`,
`Frequently Asked Questions`,
`Online - Ordering and &Purchasing Information`,
`Online - Check for available LogixPro updates`,
`About the &LogixPro Simulator`.
About dialog text fragments: `The LogixPro Simulator is an interactive
educational ...`, `... of the LogixPro-500 PLC Simulator program.`,
`Bill Simpson`, `Version: 1.87 .. (Nov/24/2012)`.

## Right-click popups (ladder canvas)

Rung popup: `Cut Rung`, `Copy Rung`, `Paste Rung Above`, `Paste Rung Below`,
`Paste Instruction`, `Edit Rung Comment`.
Instruction popup: copy / `Paste Left` / `Paste Right` / `Edit Symbol`,
`Change to XIC --] [--`, `Change to XIO --]/[--`, `Change to OTE --( )--`,
`Change to OTL --(L)--`, `Change to OTU --(U)--`, `Change to EQU (=)`,
`Change to NEQ (<>)`, `Change to LES (<)`, `Change to LEQ (<=)`,
`Change to GRT (>)`, `Change to GEQ (=>)`, `Goto DataTable`.
Force popup: `Force Bit On`, `Force Bit Off`, `Goto DataTable`,
`Goto Force Table`.

## Editor contract (Getting Started doc, verbatim behaviour)

- Left click selects an instruction or rung; **Del** deletes.
- **Double click** edits an instruction's address.
- **Right click** shows the popup edit menu above.
- Click-and-drag moves an instruction/rung onto "tiny locating boxes".
- Palette instructions are dragged and dropped into the program.
- The Edit Panel's toggle button brings the PLC Panel into view; programs are
  downloaded to the emulated PLC and placed in RUN; scan speed is adjustable.

## Other confirmed strings

- Window caption: `TLP LogixPro Simulator  - <doc>`; sim child title
  `ProSim Simulations`.
- Toolbar combos: `OFFLINE`, `No Forces`, `No Edits`, `Forces Disabled`;
  label `Driver:  CSS DDE-Link` (two spaces); `Node: 1o`.
- Open/Save filters: `(LogixPro Files *.rsl)|*.rsl|(All Files *.*)|*.*`,
  `Save LogixPro Ladder Logic file!`; overwrite confirm
  `Overwrite Existing File?`.
- Startup modal: `Select Processor Type` (processor list 1747-L5xx / TLP
  LogixPro 5/02 emulation; Communications Settings group: Driver `CSS DDE-Link`,
  Processor Node, Reply Timeout, `Who Active`), then the trial nag
  (`Version: 1.87 ...`, 15-day trial, print/save disabled, scanning limited to
  I/O, Silo, Door).
- Mode-gated messages: `Printing is only available while in PGM mode.!`,
  `Only available while in PGM mode.!`, `'PGM' mode and continue with the
  Download .?`, `The PLC Scan has been halted.!`.

## Replica deviations (deliberate)

- No trial restrictions (save/print/labs unrestricted).
- No startup modals (processor select / trial nag / loading splash).
- Live edits apply immediately (no PGM-mode download gate).