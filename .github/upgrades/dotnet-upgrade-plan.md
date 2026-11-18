# .NET 10.0 Upgrade Plan

## Execution Steps

Execute steps below sequentially one by one in the order they are listed.

1. Validate that a .NET 10.0 SDK required for this upgrade is installed on the machine and if not, help to get it installed.
2. Ensure that the SDK version specified in global.json files is compatible with the .NET 10.0 upgrade.
3. Upgrade NLayer.Core\NLayer.Core.csproj
4. Upgrade NLayer.Repository\NLayer.Repository.csproj
5. Upgrade NLayer.Service\NLayer.Service.csproj
6. Upgrade NLayer.Caching\NLayer.Caching.csproj
7. Upgrade Example.API\Example.API.csproj
8. Upgrade NLayer.Web\NLayer.Web.csproj
9. Upgrade NLayer.API\NLayer.API.csproj

## Settings

This section contains settings and data used by execution steps.

### Aggregate NuGet packages modifications across all projects

NuGet packages used across all selected projects or their dependencies that need version update in projects that reference them.

| Package Name                                           | Current Version | New Version | Description                                                 |
|:-------------------------------------------------------|:---------------:|:-----------:|:------------------------------------------------------------|
| AutoMapper.Extensions.Microsoft.DependencyInjection    | 12.0.1          |             | Deprecated - functionality included in AutoMapper           |
| FluentValidation.AspNetCore                            | 11.3.0          | 11.3.1      | Deprecated package - upgrade to recommended version         |
| Microsoft.EntityFrameworkCore                          | 8.0.3           | 10.0.0      | Recommended for .NET 10.0                                   |
| Microsoft.EntityFrameworkCore.Design                   | 8.0.3           | 10.0.0      | Recommended for .NET 10.0                                   |
| Microsoft.EntityFrameworkCore.SqlServer                | 8.0.3           | 10.0.0      | Recommended for .NET 10.0                                   |
| Microsoft.EntityFrameworkCore.Tools                    | 8.0.3           | 10.0.0      | Recommended for .NET 10.0                                   |

### Project upgrade details

This section contains details about each project upgrade and modifications that need to be done in the project.

#### NLayer.Core\NLayer.Core.csproj modifications

Project properties changes:
  - Target framework should be changed from `net8.0` to `net10.0`

#### NLayer.Repository\NLayer.Repository.csproj modifications

Project properties changes:
  - Target framework should be changed from `net8.0` to `net10.0`

NuGet packages changes:
  - Microsoft.EntityFrameworkCore should be updated from `8.0.3` to `10.0.0` (*recommended for .NET 10.0*)
  - Microsoft.EntityFrameworkCore.SqlServer should be updated from `8.0.3` to `10.0.0` (*recommended for .NET 10.0*)
  - Microsoft.EntityFrameworkCore.Tools should be updated from `8.0.3` to `10.0.0` (*recommended for .NET 10.0*)

#### NLayer.Service\NLayer.Service.csproj modifications

Project properties changes:
  - Target framework should be changed from `net8.0` to `net10.0`

NuGet packages changes:
  - AutoMapper.Extensions.Microsoft.DependencyInjection `12.0.1` (*deprecated - functionality now included directly in AutoMapper*)
  - FluentValidation.AspNetCore should be updated from `11.3.0` to `11.3.1` (*deprecated package - upgrade to recommended version*)

#### NLayer.Caching\NLayer.Caching.csproj modifications

Project properties changes:
  - Target framework should be changed from `net8.0` to `net10.0`

#### Example.API\Example.API.csproj modifications

Project properties changes:
  - Target framework should be changed from `net8.0` to `net10.0`

#### NLayer.Web\NLayer.Web.csproj modifications

Project properties changes:
  - Target framework should be changed from `net8.0` to `net10.0`

#### NLayer.API\NLayer.API.csproj modifications

Project properties changes:
  - Target framework should be changed from `net8.0` to `net10.0`

NuGet packages changes:
  - Microsoft.EntityFrameworkCore.Design should be updated from `8.0.3` to `10.0.0` (*recommended for .NET 10.0*)
