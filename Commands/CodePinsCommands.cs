using System;
using System.ComponentModel.Design;
using System.Threading.Tasks;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using CodePins.UI;
using Task = System.Threading.Tasks.Task;

namespace CodePins.Commands
{
	internal sealed class CodePinsCommands
	{
		public static readonly Guid CommandSet = new Guid("D42FCE75-90B8-4C69-9AA1-19C67E67C2C0");
		private readonly AsyncPackage _package;

		private CodePinsCommands(AsyncPackage package, OleMenuCommandService commands)
		{
			_package = package;
			Add(commands, 0x0100, async () => await ShowAsync());
			Add(commands, 0x0101, async () =>
			{
				await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
				await ToggleCurrentAsync();
			});
			Add(commands, 0x0102, () => Window?.MoveGroup(-1));
			Add(commands, 0x0103, () => Window?.MoveGroup(1));
			Add(commands, 0x0104, () => Window?.MoveItem(-1));
			Add(commands, 0x0105, () => Window?.MoveItem(1));
			Add(commands, 0x0106, () => Window?.NavigateToGroup(-1));
			Add(commands, 0x0107, () => Window?.NavigateToGroup(1));
			Add(commands, 0x0108, () => Window?.NavigateToItem(-1));
			Add(commands, 0x0109, () => Window?.NavigateToItem(1));
		}

		private static CodePinsToolWindow Window { get; set; }

		private void Add(OleMenuCommandService svc, int id, Action action)
		{
			var cmd = new OleMenuCommand((s, e) => action(), new CommandID(CommandSet, id));
			svc.AddCommand(cmd);
		}

		private void Add(OleMenuCommandService svc, int id, Func<Task> action)
		{
			var cmd = new OleMenuCommand(
				(s, e) => ThreadHelper.JoinableTaskFactory.RunAsync(action),
				new CommandID(CommandSet, id));

			svc.AddCommand(cmd);
		}

		private async Task ShowAsync()
		{
			await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
			var window =
				await _package.ShowToolWindowAsync(typeof(CodePinsToolWindow), 0, true, _package.DisposalToken);
			Window = window as CodePinsToolWindow;
		}

		private async Task ToggleCurrentAsync()
		{
			await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

			var window = await _package.ShowToolWindowAsync(
				typeof(CodePinsToolWindow),
				0,
				true,
				_package.DisposalToken);

			Window = window as CodePinsToolWindow;
			Window?.ToggleCurrent();
		}

		public static async Task InitializeAsync(AsyncPackage package)
		{
			await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
			var svc = await package.GetServiceAsync(typeof(IMenuCommandService)) as OleMenuCommandService;
			if (svc != null) new CodePinsCommands(package, svc);
		}
	}
}
