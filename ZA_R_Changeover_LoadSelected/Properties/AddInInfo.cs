using Mono.Addins;

// Declares that this assembly is an add-in
[assembly: Addin("ZA_R_Changeover_LoadSelected", "1.0")]

// Declares that this add-in depends on the scada v1.0 add-in root
[assembly: AddinDependency("::scada", "1.0")]

[assembly: AddinName("ZA_R_Changeover_LoadSelected")]
[assembly: AddinDescription("")]