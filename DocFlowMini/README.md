# DocFlow Mini

DocFlow Mini is a console app for tracking acceptance certificates and invoices. Each document in a batch gets its own delivery result, so you can retry a failed delivery by ID. Signing updates the document’s status in memory. Ptah and Vchasno simulate delivery locally using fictional rules and receipts.

Each session starts with the same six sample documents. When you exit, the app discards your changes and the session’s event history. Menu option 10 and the demo each save a separate UTF-8 JSON file in `exports/`. These files remain on disk, but the app does not import them automatically.

## Getting started

Install the .NET 10 SDK (tested with 10.0.405). The project targets `net10.0` and uses C# 12. From the parent directory, run the first command once, then build the project. Choose any of the three `dotnet run` commands to start the interactive menu, demo, or self-tests.

```sh
cd DocFlowMini
dotnet build
dotnet run
dotnet run -- --demo
dotnet run -- --self-test
```

The console interface is in Ukrainian. Enter `0` to exit or `/` to cancel the current input. Option `2` sets filters for the registry, report (`9`), and export (`10`). Press Enter to skip a filter or choose `11` to clear all filters. Use `+` and `-` to move between pages and Enter to return to the menu.

## Reproduce a delivery failure and retry

1. Run `dotnet run`. Enter `7` to send a document, `3` for the document ID, and `1` for Ptah. Press Enter to leave the timeout blank. Ptah will reject the delivery.
2. Choose `3` to view document details and enter ID `3`. Check that the status is still `Signed` and the history contains a `DeliveryFailed` event. Press Enter.
3. Enter `7`, `3`, and `2` to retry through Vchasno. Press Enter to leave the timeout blank. Vchasno will return receipt `VC-0003`.
4. Enter `3` → `3` → `+`. The second page of the event history should show `Sent`. Press Enter, then enter `0` to exit.
5. To try cancellation, start a new session and enter `7` → `6` → `1` → `10`. This sets a 10 ms timeout for a simulated 400 ms delay.

## Verify the results

After sending the batch and retrying document 3 through the other provider, `--demo` prints the following totals. In the output, `Разом` means “Total” and `грн` means Ukrainian hryvnias (UAH).

```text
Draft · 2 · 1200,50 грн
Signed · 1 · 150,75 грн
Sent · 4 · 7648,75 грн
Разом · 7 · 9000,00 грн
```

The demo reads the exported JSON file back, verifies its contents, and prints the file path.

After making changes, run `dotnet run -- --self-test`. Look for `Пройдено 15/15 · помилок 0` (15 of 15 passed, 0 errors). If you see `FAIL`, use the scenario number, error message, and stack trace to locate the failing check in [SelfTests.cs](Scenarios/SelfTests.cs).

Both the demo and the self-tests return exit code `0` on success. In zsh, run `echo $?` immediately afterward to check the exit code.

## Project structure

| Location | Contents |
|---|---|
| [Program.cs](Program.cs) | Startup and dependency wiring |
| ConsoleUi/ | Menu commands, input parsing, and tables |
| Domain/ | Document state transitions and event history |
| Application/ | Document operations, filters, pagination, and reports |
| Delivery/ | Sender interface and two simulated providers |
| Infrastructure/ | Sample data and JSON export |
| Scenarios/ | Demo and self-tests |
| docs/ | [Start learning (in Ukrainian)](docs/LEARNING.md#route) |
