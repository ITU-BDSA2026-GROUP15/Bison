#Bison

Bison is a Razor Pages web application for observing and commenting on bird observations. It is  built as the group project in the course *Analysis, Design and Software Architecture* (ITU-BDSA2026).

## Getting started

Clone the repository and run the web application from the repository root:

```bash
dotnet run --project src/Bison.Web
```

## URL for webapp:

```
https://bdsagroup15bison-cgasdggzfrheb4cx.germanywestcentral-01.azurewebsites.net
```

Works a looot better in Chrome especially with authentication

## Generating the Dafny wrapper

The filtering logic is verified in Dafny (`src/Bison.Infrastructure/Dafny/`) and compiled to C#.
`Wrapper.cs` is **generated**, so do not edit it by hand. Change the `.dfy` files and regenerate instead.

**Requirements:** Dafny 4.11.0 (`dotnet tool install --global dafny --version 4.11.0`) and .NET.
**Steps:**

1. Go to the Dafny folder:
```
   cd src/Bison.Infrastructure/Dafny
```
2. Generate the C# wrapper. The project uses the `DafnyRuntime` NuGet package
```
   dafny translate cs --no-verify Wrapper.dfy --output ../DafnyWrapper/Wrapper.cs
```
3. Check the  `Wrapper.cs` is in `src/Bison.Infrastructure/DafnyWrapper/` with the newly generated file.
4. Build the project.

**Usage from C#:**
```csharp
DafnyWrapper.Wrap.Filter(root, observations);
```
Note that `observations` must be a `Dafny.ISequence<DafnyObservation>`, not a `List`. Add `using Dafny;` to use `Sequence<T>.FromArray(...)` to create it.
