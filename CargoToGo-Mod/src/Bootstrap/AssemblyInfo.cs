// AssemblyInfo.cs - assembly attributes of CargoToGo (InternalsVisibleTo for the test project).

using System.Reflection;
using System.Runtime.CompilerServices;
using CargoToGo.Bootstrap;

// the assembly carries the mod version (Sonar S3904); a test keeps ModVersion = manifest.json
[assembly: AssemblyVersion(CargoToGoPlugin.ModVersion)]

// The unit tests see the internal pure rules (PackPlan, CargoNames) straight from this project in quality runs (Stryker
// mutates THIS code).
[assembly: InternalsVisibleTo("CargoToGo.UnitTests")]
