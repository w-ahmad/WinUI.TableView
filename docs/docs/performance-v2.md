# Performance in v2.0

This page collects what got faster between WinUI.TableView v1.5.2 and v2.0, with measurements. The gains come from three changes:

- **The row host.** `TableView` hosts its rows in an `ItemsRepeater` and stores row and cell selections as index ranges instead of one entry per row or cell.
- **Column virtualization.** Rows and the header row only have cells and headers for the columns in or near the viewport.
- **The collection view.** Sorting reads each value once, a filter change rebuilds the view once, and copying no longer sorts the cells again for every cell.

The largest differences show on large tables: v1.5.2 slows down sharply as rows or columns are added, and v2.0 does not. Loading a table of ordinary width takes about as long as before.

## At a glance

| Operation | v1.5.2 | v2.0 |
|---|---|---|
| Select all rows, 200,000 rows | 6.2–13.1 s | 7–14 ms |
| Select a range of 1,000,000 cells | 0.55–0.75 s | 0.2 ms |
| Sort 1,000,000 rows by a number column | 8.9–11.9 s | 0.49–0.64 s |
| Filter 100,000 rows down to 20% | 4.9–6.5 s | 82–89 ms |
| Copy all rows, 100 rows × 10 columns | 2.2–6.8 s | 5–6 ms |
| Add 500 columns to a loaded table | 82–85 s | 0.17 s |
| Load 1,000 rows × 200 columns | 11.7–16.5 s | 0.38–0.45 s |
| Scroll, median frame | 22–24 ms | 17–20 ms |

[How these were measured](#how-these-were-measured) is at the end of the page.

## Selection

A selection is stored as ranges, so its cost no longer depends on how many rows or cells it covers.

| Select all rows | v1.5.2 | v2.0 |
|---|---|---|
| 50,000 rows | 0.51–1.46 s | 7–14 ms |
| 200,000 rows | 6.2–13.1 s | 7–14 ms |
| 1,000,000 rows | not measured | 7–14 ms |

| Select a cell range, from the first cell to the last | v1.5.2 | v2.0 |
|---|---|---|
| 2,000 rows × 10 columns | 26–33 ms | 0.3–0.4 ms |
| 10,000 rows × 10 columns | 175–213 ms | 0.3 ms |
| 100,000 rows × 10 columns | 0.55–0.75 s | 0.2 ms |
| 1,000,000 rows × 10 columns | 1.9–2.3 s | 0.3 ms |

In v2.0 the time is the same at every size. The first selection in a process is slower, 20–45 ms for rows and 1–2 ms for cells, because .NET compiles the code on first use; that does not depend on the size either.

Selecting all 200,000 rows added 46 MB of managed memory in v1.5.2 and no measurable amount in v2.0.

Select all with `SelectionUnit="Cell"` is not in the table, because v1.5.2 selected no cells there: on 100,000 rows it took 76–78 s and left the selection empty. v2.0 selects every cell, in 0.1 ms.

## Sorting

| Sort by a number column | v1.5.2 | v2.0 |
|---|---|---|
| 50,000 rows | 0.48–1.02 s | 66–134 ms |
| 200,000 rows | 2.0–2.5 s | 109–273 ms |
| 1,000,000 rows | 8.9–11.9 s | 0.49–0.64 s |

A sort also allocates far less. Sorting 1,000,000 rows by a number allocated 1.9 GB before the sort was changed and 54 MB after it, measured on the collection view alone in [#521](https://github.com/w-ahmad/WinUI.TableView/pull/521).

## Filtering

| Add a filter that keeps 20% of the rows | v1.5.2 | v2.0 |
|---|---|---|
| 5,000 rows | 0.81–1.05 s | 31–38 ms |
| 20,000 rows | 1.39 s | 36–37 ms |
| 100,000 rows | 4.9–6.5 s | 82–89 ms |
| 1,000,000 rows | not measured | 193–224 ms |

Removing the filter again takes 27–47 ms in both versions.

## Copy and export

`GetAllContent`, which the "copy all" and export commands use:

| Rows × 10 columns | v1.5.2 | v2.0 |
|---|---|---|
| 100 | 2.2–6.8 s | 5–6 ms |
| 2,000 | did not finish in 49 minutes | not measured |
| 5,000 | not measured | 4–11 ms |
| 20,000 | not measured | 20 ms |
| 100,000 | not measured | 102–122 ms |

## Wide tables

With column virtualization, a table creates cells for the columns in view, whatever the number of columns.

| | v1.5.2 | v2.0 |
|---|---|---|
| Add 500 columns to a loaded table of 200 rows | 82–85 s | 0.17 s |
| The same, including the layout that follows | 95–98 s | 0.31 s |
| Cells / elements in the visual tree afterwards | 8,500 / 75,939 | 252 / 2,357 |
| Managed memory added | 98 MB | 4 MB |
| Load 1,000 rows × 200 columns | 11.7–16.5 s | 0.38–0.45 s |
| Cells / elements in the visual tree | 3,400 / 30,639 | 240 / 2,258 |

See [Column virtualization](performance.md#column-virtualization) for how it works and what it means for your code.

## Scrolling and loading

| 100,000 rows × 10 columns | v1.5.2 | v2.0 |
|---|---|---|
| Scroll, median frame | 22–24 ms | 17–20 ms |
| Scroll, 95th percentile frame | 39–53 ms | 30–37 ms |
| Scroll, slowest frame | 66–73 ms | 33–146 ms |
| Load, first time in the process | 699–702 ms | 615–647 ms |
| Load, later times | 313–375 ms | 245–343 ms |
| 10 `ItemsSource` swaps of 2,000 rows | 306–426 ms | 268–378 ms |

Typical scroll frames are shorter in v2.0. Its slowest frame is not: in two of four scroll passes one frame took 85 and 146 ms, where v1.5.2 stayed at 66–73 ms. Loading and swapping the source are within the run-to-run variation of each other.

## Uno Platform WebAssembly

First display of a 44-row table with two template columns, opened by a click, in interpreter mode (a plain `dotnet publish -c Release`). Median of 8 runs, time until the last long task ends:

| Table | v1.5.2 | v2.0 |
|---|---|---|
| Two template columns | 3.4 s | 2.5 s |
| Eight template columns | 6.8 s | 5.3 s |

## How these were measured

Except for the WebAssembly table, the numbers come from one benchmark run on both versions: the `v1.5.2` tag and `main` at `1c14fb8`, WinUI, Release x64, in the test host, on one machine (Intel Core Ultra 7 165H, 64 GB). Each version ran twice, in separate processes, and the tables show the range across the runs.

- The table is 1200 × 700 pixels with ten 120-pixel columns, two number columns and eight text columns, bound to a `List<T>` of plain objects.
- Times are measured around the call and the `UpdateLayout` that follows it.
- Scrolling is 150 jumps of 400 pixels, one per rendered frame, timed from the jump to the next frame. It is not a recording of a touch or wheel scroll.
- The first time an operation runs in a process, .NET also compiles its code. Where that shows in a table, the text says so. For copying, the 100-row figure of v2.0 includes it: 300 rows took 3 ms.
- "Not measured" means the benchmark stopped growing the table for that version once a step took more than a few seconds.

The WebAssembly numbers were taken in Edge on the same machine with a test app on Uno.WinUI 7.0.65, against the v1.5.2 package and a build of `main`.

Your numbers will differ with the machine, the columns and the data. The ratios between the versions are the point, not the absolute times.

## Related articles

- [Performance guidance](performance.md)
- [Breaking changes in v2.0](breaking-changes-v2.md)
