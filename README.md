# SCIRE Foundation

Shared foundation packages for SCIRE-based, feature-oriented applications.

The repository provides stable contracts and runtime infrastructure for contexts, coordinates, schemas, features, plugins, configuration, and application composition.

## Packages

| Package                                     | Purpose                                                  |
| ------------------------------------------- | -------------------------------------------------------- |
| `SCIRE.Foundation.Abstractions`             | Core contracts and shared domain abstractions            |
| `SCIRE.Foundation.Runtime`                  | Configuration, coordinates and application composition   |
| `SCIRE.Foundation.Service.Evaluation`       | Evaluation submissions, logging and DRES integration     |
| `SCIRE.Foundation.ImageManipulation`        | Typed images, transforms, filters and tensor export      |
| `SCIRE.Foundation.ImageManipulation.Codecs` | Optional JPEG and PNG support through SkiaSharp          |
| `SCIRE.Foundation.ImageManipulation.Magick` | Optional image sequences and Magick.NET tools            |

## Image manipulation

See the [API specification](docs/image-manipulation-api.md), [usage examples](src/SCIRE.Foundation.ImageManipulation/README.md) and [ImageSharp reference inventory](docs/image-manipulation-coverage.md). The imaging packages use .NET 11 and C# 15. All other packages still target .NET 10.

```csharp
using SCIRE.Foundation.ImageManipulation;

var frame = Image<Rgb24>.FromBytes(width, height, rgbBytes);
var regions = SpatialGrid.ClipSpatial.GetRegions(width, height);
var patch = frame.Extract(regions[0].Bounds);
var thumbnail = frame.Resize(new Pad(390, 220));
```

## File timelines

`FileTimeCoordinate` owns the context and schema of a point. It composes a `FileCoordinate` (stored path) and a `TimeCoordinate` (offset and tolerance). Construct a `FileShot` from two ordered points on the same timeline. A sampled point can belong to several shots through `AddShot`.

```csharp
var file = new FileCoordinate(Guid.NewGuid(), "./bin/clip.mp4");
var start = new FileTimeCoordinate(Guid.NewGuid(), context, schemaId, file, TimeSpan.Zero);
var end = new FileTimeCoordinate(Guid.NewGuid(), context, schemaId, file, TimeSpan.FromSeconds(2));
var shot = new FileShot(Guid.NewGuid(), new FileTimeSpan(start, end));
var sample = new FileTimeCoordinate(Guid.NewGuid(), shot, TimeSpan.FromSeconds(1));
```

## Structure

```text
scire-foundation/
├── src/
│   ├── SCIRE.Foundation.Abstractions/
│   ├── SCIRE.Foundation.Service.Evaluation/
│   ├── SCIRE.Foundation.Runtime/
│   ├── SCIRE.Foundation.ImageManipulation/
│   ├── SCIRE.Foundation.ImageManipulation.Codecs/
│   └── SCIRE.Foundation.ImageManipulation.Magick/
├── tests/
│   ├── SCIRE.Foundation.Abstractions.Tests/
│   ├── SCIRE.Foundation.Service.Evaluation.Tests/
│   ├── SCIRE.Foundation.Runtime.Tests/
│   └── SCIRE.Foundation.ImageManipulation.Tests/
└── SCIRE.Foundation.sln
```

## Development

Requirements:

* .NET 11 SDK and .NET 10 runtime for existing tests

Build and test:

```shell
dotnet restore
dotnet build --configuration Release
dotnet test --configuration Release
```

Create the NuGet package:

```shell
dotnet pack src/SCIRE.Foundation.Abstractions \
    --configuration Release \
    --output artifacts/packages
```

## Consuming the Package

Packages are published through the `net-cscience` GitHub Packages feed.

GitHub requires authentication for NuGet downloads, including public packages.

Create a GitHub Personal Access Token (classic) with:

```text
read:packages
```

Register the feed:

```powershell
$env:GITHUB_PACKAGES_TOKEN = "<YOUR_CLASSIC_PAT>"

dotnet nuget add source `
    "https://nuget.pkg.github.com/net-cscience/index.json" `
    --name "scire-github" `
    --username "<YOUR_GITHUB_USERNAME>" `
    --password $env:GITHUB_PACKAGES_TOKEN `
    --valid-authentication-types basic
```

Add the package:

```powershell
dotnet add path/to/YourProject.csproj `
    package SCIRE.Foundation.Abstractions `
    --version 0.1.0-alpha.2
```

Never commit access tokens to the repository.

## Status

The project is in early development. Package APIs may change before the first stable release.
