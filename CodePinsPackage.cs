using System;
using System.ComponentModel.Design;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.Shell;
using CodePins.Commands;
using Microsoft.VisualStudio.Shell.Interop;
using Task = System.Threading.Tasks.Task;

[assembly: ProvideCodeBase(
    AssemblyName = "CodePins",
    Version = "1.0.0.0",
    CodeBase = "$PackageFolder$\\CodePins.dll")]

namespace CodePins
{
    [PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
    [InstalledProductRegistration("CodePins", "Закладки методов, свойств и XAML-узлов", "1.0")]
    [ProvideMenuResource("Menus.ctmenu", 1)]
    [ProvideToolWindow(typeof(UI.CodePinsToolWindow), Style = VsDockStyle.Tabbed, Window = ToolWindowGuids.SolutionExplorer)]
    [ProvideAutoLoad(UIContextGuids80.NoSolution, PackageAutoLoadFlags.BackgroundLoad)]
    [Guid(PackageGuid)]
    public sealed class CodePinsPackage : AsyncPackage
    {
        public const string PackageGuid = "8B2A0F8E-4A20-4F18-95B4-4B98BD731A21";
        protected override async Task InitializeAsync(CancellationToken cancellationToken, IProgress<ServiceProgressData> progress)
        {
            await JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
            await CodePinsCommands.InitializeAsync(this);
        }
    }
}
