# Performance in v2.0

This page collects what got faster between WinUI.TableView v1.5.2 and v2.0, with measurements. The gains come from three changes:

- **The row host.** `TableView` hosts its rows in an `ItemsRepeater` and stores row and cell selections as index ranges instead of one entry per row or cell.
- **Column virtualization.** Rows and the header row only have cells and headers for the columns in or near the viewport.
- **The collection view.** Sorting reads each value once, a filter change rebuilds the view once, and copying no longer sorts the cells again for every cell.

The largest differences show on large tables: v1.5.2 slows down sharply as rows or columns are added, and v2.0 does not. Loading a table of ordinary width takes about as long as before.

## At a glance

| Operation | v1.5.2 | v2.0 | Faster by |
|---|---|---|---|
| Select all rows, 1,000,000 rows | 2 min 22 s | 6–14 ms | 10,000× |
| Select all rows, 200,000 rows | 6.2–13.1 s | 6–14 ms | 440× |
| Select a range of 1,000,000 cells | 0.55–0.75 s | 0.2 ms | 2,400× |
| Sort 1,000,000 rows by a number column | 8.9–11.9 s | 0.49–0.64 s | 14× |
| Filter 1,000,000 rows down to 20% | 4.0–4.6 min | 0.18–0.22 s | 1,100× |
| Filter 100,000 rows down to 20% | 2.9–6.5 s | 74–97 ms | 30× |
| Copy all rows, 800 rows × 10 columns | 28.7 min | 16 ms | 110,000× |
| Copy all rows, 100 rows × 10 columns | 2.2–6.8 s | 3–6 ms | 360× |
| Add 500 columns to a loaded table | 82–85 s | 0.17 s | 470× |
| Load 1,000 rows × 200 columns | 11.7–16.5 s | 0.38–0.45 s | 26× |
| Scroll, median frame | 22–24 ms | 17–20 ms | 1.1× |

"Faster by" is the fastest v1.5.2 run divided by the slowest v2.0 run, rounded to two figures. [How these were measured](#how-these-were-measured) is at the end of the page.

## Selection

A selection is stored as ranges, so its cost no longer depends on how many rows or cells it covers.

| Select all rows | v1.5.2 | v2.0 | Faster by |
|---|---|---|---|
| 50,000 rows | 0.51–1.46 s | 6–14 ms | 37× |
| 200,000 rows | 6.2–13.1 s | 6–14 ms | 440× |
| 1,000,000 rows | 2 min 22 s | 6–14 ms | 10,000× |

| Select a cell range, from the first cell to the last | v1.5.2 | v2.0 | Faster by |
|---|---|---|---|
| 2,000 rows × 10 columns | 26–33 ms | 0.3–0.4 ms | 60× |
| 10,000 rows × 10 columns | 175–213 ms | 0.3 ms | 670× |
| 100,000 rows × 10 columns | 0.55–0.75 s | 0.2 ms | 2,400× |
| 1,000,000 rows × 10 columns | 1.9–2.3 s | 0.3 ms | 6,100× |

In v2.0 the time is the same at every size. The first selection in a process is slower, 20–45 ms for rows and 1–2 ms for cells, because .NET compiles the code on first use; that does not depend on the size either.

Selecting all rows added 46 MB of managed memory at 200,000 rows and 295 MB at 1,000,000 rows in v1.5.2, and no measurable amount in v2.0.

Select all with `SelectionUnit="Cell"` is not in the table, because v1.5.2 selected no cells there: on 100,000 rows it took 76–78 s and left the selection empty. v2.0 selects every cell, in 0.1 ms.

## Sorting

| Sort by a number column | v1.5.2 | v2.0 | Faster by |
|---|---|---|---|
| 50,000 rows | 0.48–1.02 s | 66–134 ms | 3.6× |
| 200,000 rows | 2.0–2.5 s | 109–273 ms | 7.2× |
| 1,000,000 rows | 8.9–11.9 s | 0.49–0.64 s | 14× |

A sort also allocates far less. Sorting 1,000,000 rows by a number allocated 1.9 GB before the sort was changed and 54 MB after it, 35× less, measured on the collection view alone in [#521](https://github.com/w-ahmad/WinUI.TableView/pull/521).

## Filtering

| Add a filter that keeps 20% of the rows | v1.5.2 | v2.0 | Faster by |
|---|---|---|---|
| 5,000 rows | 0.42–1.05 s | 30–38 ms | 11× |
| 20,000 rows | 0.64–1.39 s | 36–42 ms | 15× |
| 100,000 rows | 2.9–6.5 s | 74–97 ms | 30× |
| 1,000,000 rows | 4.0–4.6 min | 0.18–0.22 s | 1,100× |

Removing the filter again is not faster. Up to 100,000 rows it takes 26–50 ms in both versions. At 1,000,000 rows it took 57–60 ms in v1.5.2 and 42–104 ms in v2.0.

## Copy and export

`GetAllContent`, which the "copy all" and export commands use:

| Rows × 10 columns | v1.5.2 | v2.0 | Faster by |
|---|---|---|---|
| 100 | 2.2–6.8 s | 3–6 ms | 360× |
| 200 | 16.4–17.0 s | 3–4 ms | 4,500× |
| 400 | 3 min 17 s | 3–4 ms | 47,000× |
| 800 | 28 min 42 s | 16 ms | 110,000× |
| 2,000 | stopped after 49 minutes, unfinished | 5 ms | over 570,000× |

In v1.5.2 the time grows about tenfold each time the row count doubles, so larger tables could not be run to the end: by that growth, 5,000 rows would take days. v2.0 on its own:

| Rows × 10 columns | v2.0 |
|---|---|
| 5,000 | 4–13 ms |
| 20,000 | 20–100 ms |
| 100,000 | 0.10–0.36 s |

## Wide tables

With column virtualization, a table creates cells for the columns in view, whatever the number of columns.

| | v1.5.2 | v2.0 | Better by |
|---|---|---|---|
| Add 500 columns to a loaded table of 200 rows | 82–85 s | 0.17 s | 470× faster |
| The same, including the layout that follows | 95–98 s | 0.31 s | 300× faster |
| Cells in the visual tree afterwards | 8,500 | 252 | 34× fewer |
| Elements in the visual tree afterwards | 75,939 | 2,357 | 32× fewer |
| Managed memory added | 98 MB | 4 MB | 24× less |
| Load 1,000 rows × 200 columns | 11.7–16.5 s | 0.38–0.45 s | 26× faster |
| Cells in the visual tree | 3,400 | 240 | 14× fewer |
| Elements in the visual tree | 30,639 | 2,258 | 14× fewer |

See [Column virtualization](performance.md#column-virtualization) for how it works and what it means for your code.

## Scrolling and loading

| 100,000 rows × 10 columns | v1.5.2 | v2.0 | Faster by |
|---|---|---|---|
| Scroll, median frame | 22–24 ms | 17–20 ms | 1.1× |
| Scroll, 95th percentile frame | 39–53 ms | 30–37 ms | 1.1× |
| Scroll, slowest frame | 66–73 ms | 33–146 ms | not faster |
| Load, first time in the process | 699–702 ms | 615–647 ms | 1.1× |
| Load, later times | 313–375 ms | 245–343 ms | about the same |
| 10 `ItemsSource` swaps of 2,000 rows | 306–426 ms | 268–378 ms | about the same |

Typical scroll frames are shorter in v2.0. Its slowest frame is not: in two of four scroll passes one frame took 85 and 146 ms, where v1.5.2 stayed at 66–73 ms. Loading and swapping the source are within the run-to-run variation of each other.

## Uno Platform WebAssembly

First display of a 44-row table with two template columns, opened by a click, in interpreter mode (a plain `dotnet publish -c Release`). Median of 8 runs, time until the last long task ends:

| Table | v1.5.2 | v2.0 | Faster by |
|---|---|---|---|
| Two template columns | 3.4 s | 2.5 s | 1.4× |
| Eight template columns | 6.8 s | 5.3 s | 1.3× |

## How these were measured

Except for the WebAssembly table, the numbers come from one set of benchmarks run on both versions: the `v1.5.2` tag and `main` at `1c14fb8`, WinUI, Release x64, in the test host, on one machine (Intel Core Ultra 7 165H, 64 GB). Each case ran at least twice, in separate processes, and the tables show the range across all runs. Where a cell has one figure and no range, the runs agreed after rounding. The exceptions are two v1.5.2 cases that took too long to repeat and ran once: select all at 1,000,000 rows, and copy at 800 rows.

- The table is 1200 × 700 pixels with ten 120-pixel columns, two number columns and eight text columns, bound to a `List<T>` of plain objects.
- Times are measured around the call and the `UpdateLayout` that follows it.
- "Faster by" divides the fastest v1.5.2 run by the slowest v2.0 run and rounds to two figures, so run-to-run variation counts against v2.0. For the WebAssembly table it divides the medians.
- Scrolling is 150 jumps of 400 pixels, one per rendered frame, timed from the jump to the next frame. It is not a recording of a touch or wheel scroll.
- The first time an operation runs in a process, .NET also compiles its code. The selection, filtering and copy cases run a small table first, so that cost is not in their figures; where it is, the text says so.
- v1.5.2 was stopped by hand on the 2,000-row copy after 49 minutes at full CPU. That row is a lower bound, not a finished run.

The WebAssembly numbers were taken in Edge on the same machine with a test app on Uno.WinUI 7.0.65, against the v1.5.2 package and a build of `main`.

Your numbers will differ with the machine, the columns and the data. The ratios between the versions are the point, not the absolute times.

## Related articles

- [Performance guidance](performance.md)
- [Breaking changes in v2.0](breaking-changes-v2.md)
