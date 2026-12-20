# Tools365 regression tests

Run from the repository root using the .NET 11 SDK and PowerShell.

```powershell
.\tests\Run-Tests.ps1 -UnitOnly
.\tests\Run-Tests.ps1
```

The first command runs unit tests without launching WinUI. These include generating and reopening a single-page invoice and a 100-item quotation as PDFs. The second also builds an unpackaged x64 Release app in `bin/flaui` and exercises it with FlaUI and UIA3. The PDF tests in FlaUI check validation and save both document types through the Windows file picker. Use an unlocked Windows desktop and leave the keyboard idle during this run. Each UI test starts its own app process and closes it afterward.

The navigation tests open Room Area & Volume Calculator and Subscription Tracker under Utility. AdditionalToolTests checks trip expenses, gratuity eligibility, and text differences. Its image test saves a QR code as PNG, opens it in Image Size Converter, resizes it, and saves a JPEG copy. The test removes both temporary images afterward.

FormConsistencyTests checks the Petrol vs EV Cost Comparator, compares editor window sizes, and verifies that a QR preview fits after a manual resize. It also focuses the editable part of a compact NumberBox in six tools, clicks the heading to dismiss the spinner, and reopens the field. LayoutTests compares input heights and checks the appliance row and delete button.

The script directs the trackers and card preferences to `tests/Tools365.FlaUI.Tests/obj/tracker-data` through the test build's runtime configuration. Each test uses its own card preferences file and keeps it across restarts within that test. Regular builds use the user's local app data.

To rerun the UI cases against the isolated build, use the following commands from the repository root.

```powershell
$env:TOOLS365_EXE = (Resolve-Path .\bin\flaui\Tools365.exe).Path
Set-Location tests
dotnet test --project Tools365.FlaUI.Tests
```

The local `global.json` selects Microsoft.Testing.Platform. Keep desktop tests in the same xUnit collection so they do not compete for keyboard focus.

## Navigation and tool windows

Each category has one smoke test. It checks the card count and opens and closes each expected window by name. The cases cover 10 Family, 4 Health, 4 Finance, 7 Utility, 6 Education, 10 Technology and 7 Business cards. They verify that the windows render content. Functional coverage is listed below.

| Area | Exercise | Expected result |
| --- | --- | --- |
| Navigation | Switch between categories repeatedly and choose Back from Utility | Finance returns and the GST calculator opens. |
| Pill rendering | Compare the Technology pill before selection and after its animation settles | The pill retains its original pixel bounds. |
| Settings | Select Dark and Acrylic with a tool open, restart and select Light and Mica | Both preferences survive restart and the tool stays open during changes. |
| Search | Resize the launcher from wide to compact | Search matches the height and top edge of Settings. The compact button remains beside Settings. |
| Search results | Alternate broad, narrow and empty results, star a match, open it and go back | Results stay unique, the original category returns and Home reflects the star. |
| Search while resizing | Type successive queries, edit in the compact flyout, then choose a pill | Both inputs share the current query. Earlier searches cannot replace the chosen category. |
| Window sizing | Calculate GST, open CAGR, return to GST and then close and reopen it | The active form retains its results and expanded height. A new form returns to the initial size with empty input. |
| Home | Star tools in Utility and Health, restart, open a favorite and remove both | Home restores the starred tools and displays instructions when empty. |
| Desktop cards | Move a card, dismiss it with X and restart | The card reappears at its saved position. Open works after closing the launcher, and Unpin removes the card. |
| Relaunch | Pin from Home, close the launcher, then launch Tools365 again | The existing launcher returns and its pin button removes the original desktop card. |
| Kubernetes | Inspect Technology and open the resource calculator | All five child titles appear only in the planner, and Copy YAML becomes available. |
| GST inclusive | Choose Inclusive to exclusive, enter ₹1,499 at 18%, calculate and clear the amount | The result shows ₹1,270.34 before tax, ₹228.66 tax and ₹1,499.00 total. Clearing the input hides the result. |
| GST exclusive | Enter ₹1,499 at 18%, then change the calculation mode | The result shows ₹269.82 GST and ₹1,768.82 total. Changing mode clears the result. |
| CAGR and EPF | Calculate growth over two years and a zero-return EPF estimate | Each result shows the individual amounts and the final rate or corpus. |
| Calculator layouts | Inspect Electricity, Vaccination, Age, GPA, Units and the YAML/JSON card | Inputs, actions and results align. The vaccination profile opens without a floating prompt. |
| Rate validation | Enter a negative rate and correct it to zero | A temporary warning clears on editing. The base price equals the total. |

GST base price unit tests also cover fractional percentages, zero amounts, negative inputs, midpoint rounding, and reconciliation to the original total.

## Purchase order generator

Under Business, open PO generator and enter a supplier and at least one item. Generate once and switch Output format to preview the same order in plain text, JSON, XML, EDIFACT or X12. Editing an input clears the preview and disables Copy and Save until the next generation.

JSON and XML use UTF-8, ISO calendar dates, numeric amounts and matching field names. The XML root is `purchaseOrder`. The two EDI options save as `.edi`. Leave both routing IDs empty to generate only the message, or enter both for an interchange.

- UN/EDIFACT ORDERS D.96A uses UNOC Latin-1, release characters for delimiters and an optional UNB/UNZ envelope.
- ANSI X12 850 version 004010 uses ASCII, EA units and an optional ISA/GS envelope with ZZ partner identifiers. The test checkbox sets ISA15 to T. Otherwise it is P.

These are general mappings. Check the trading partner's required qualifiers, product identifiers and envelope rules before sending a file. The generator only produces local files.

Unit tests check escaping, amounts, optional fields and control counts. FlaUI checks format switching, invalid routing IDs, the X12 test flag and saving through the Windows file dialog.

## BMI calculator

| Area | Exercise | Expected result |
| --- | --- | --- |
| Keyboard | Type 70.5, move left twice, backspace, type 2 | The source reads 72.5 and pounds read 159.8. The decimal separator follows the current culture. |
| Metric | Enter 70.00 kg and 175 cm | Trailing zeros remain. Conversions show 154.3 lb and 5 ft 8.9 in. BMI displays 22.9. |
| Clearing | Erase weight and height after calculation | Converted fields, previous result and notification disappear. |
| Imperial | Enter 154.32 lb and 5 ft 9.5 in | Conversions show 70.0 kg and 176.5 cm. BMI displays 22.5. |
| Precision | Enter 140.52 lb and 5 ft 9 in | BMI displays 20.8 using the original measurements. |
| Invalid input | Replace inches with invalid text, then erase it | An invalid component clears centimeters and prevents calculation. Blank inches allow feet only. |
| Validation | Calculate with zero weight | A temporary warning appears and closes without a result. |
| Rollover and reopening | Enter 182.87 cm, close the tool, then reopen | The height converts to 6 ft 0.0 in. The next window starts empty. |

Unit cases also cover decimal cultures, blank and malformed values, optional height components, conversion precision, and non-finite or out-of-range calculations.
