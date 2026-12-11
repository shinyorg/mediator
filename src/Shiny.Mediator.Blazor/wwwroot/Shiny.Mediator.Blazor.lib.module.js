// Blazor JS initializer: Blazor imports '{AssemblyName}.lib.module.js' from every referenced
// Razor class library while it boots, before any .NET code runs. Loading Mediator.js from here
// means apps no longer need <script src="_content/Shiny.Mediator.Blazor/Mediator.js"></script>.
// Apps that still include that tag keep working - the guard skips the second load.
if (!window.MediatorServices)
    await import('./Mediator.js');
