// AssemblyInfo.cs - assembly attributes of CargoToGo (InternalsVisibleTo for the test project).

using System.Runtime.CompilerServices;

// The unit tests see the internal pure rules (PackPlan, CargoNames) straight from this project in quality runs (Stryker
// mutates THIS code).
[assembly: InternalsVisibleTo("CargoToGo.UnitTests")]
