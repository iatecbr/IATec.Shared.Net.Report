# Third-Party Notices

This repository distributes and depends on third-party software components under their respective open-source licenses.

## Runtime Package Dependencies

| Package | Version | License (SPDX) | Applicable Library | License Reference |
|---------|---------|----------------|--------------------|-------------------|
| FluentResults | 4.0.0 | MIT | IATec.Shared.Net.Report.Abstractions | https://github.com/altmann/FluentResults/blob/master/LICENSE |
| QuestPDF | 2025.1.1 | QuestPDF License (Community / Professional / Enterprise) | IATec.Shared.Net.Report.QuestPdf | https://www.questpdf.com/license/guide.html |
| Microsoft.Extensions.Logging.Abstractions (and its transitive Microsoft.Extensions.* packages) | 10.0.13 | MIT | Core, QuestPdf | https://github.com/dotnet/runtime/blob/main/LICENSE.TXT |
| Microsoft.AspNetCore.App (FrameworkReference) | 10.0.x | MIT | IATec.Shared.Net.Report.AspNetCore | https://github.com/dotnet/aspnetcore/blob/main/LICENSE.txt |

| Microsoft.Bcl.TimeProvider (net481 only) | 9.0.0 | MIT | Core | https://github.com/dotnet/runtime/blob/main/LICENSE.TXT |
| System.Collections.Immutable (net481 only) | 9.0.0 | MIT | Abstractions, Core, QuestPdf | https://github.com/dotnet/runtime/blob/main/LICENSE.TXT |
| System.Memory (net481 only) | 4.6.3 | MIT | Abstractions, Core, QuestPdf | https://github.com/dotnet/runtime/blob/main/LICENSE.TXT |
| System.Threading.Tasks.Extensions (net481 only) | 4.6.3 | MIT | Abstractions, Core, QuestPdf | https://github.com/dotnet/runtime/blob/main/LICENSE.TXT |
> **Important notice regarding QuestPDF:** `IATec.Shared.Net.Report.QuestPdf` requires the consuming application to select a valid QuestPDF license explicitly according to the [official QuestPDF license guide](https://www.questpdf.com/license/guide.html).

## Test-Only Dependencies (Not Distributed in NuGet Packages)

| Package | Version | License (SPDX) | License Reference |
|---------|---------|----------------|-------------------|
| Microsoft.NET.Test.Sdk | 17.14.1 | MIT | https://github.com/microsoft/vstest/blob/main/LICENSE |
| xunit | 2.9.3 | Apache-2.0 | https://github.com/xunit/xunit/blob/main/LICENSE |
| xunit.runner.visualstudio | 3.1.4 | Apache-2.0 | https://github.com/xunit/xunit/blob/main/LICENSE |
| coverlet.collector | 6.0.4 | MIT | https://github.com/coverlet-coverage/coverlet/blob/main/LICENSE |
| FsCheck / FsCheck.Xunit | 2.16.6 | BSD-3-Clause | https://github.com/fscheck/FsCheck/blob/master/LICENSE |
| Microsoft.AspNetCore.Mvc.Testing | 10.0.13 | MIT | https://github.com/dotnet/aspnetcore/blob/main/LICENSE.txt |
