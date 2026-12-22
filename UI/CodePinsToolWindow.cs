using CodePins.Model;
using EnvDTE;
using Microsoft.VisualStudio.Shell;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Debugger = EnvDTE.Debugger;
using TextSelection = EnvDTE.TextSelection;

namespace CodePins.UI
{
	public sealed class CodePinsToolWindow : ToolWindowPane
	{
		public CodePinsToolWindow() : base(null)
		{
			Caption = "CodePins";
			Content = new CodePinsControl();
		}

		public void ToggleCurrent()
		{
			var control = (CodePinsControl)Content;
			control.Dispatcher.VerifyAccess();
			control.ToggleCurrent();
		}

		public void MoveGroup(int delta)
		{
			var control = (CodePinsControl)Content;
			control.Dispatcher.VerifyAccess();
			control.MoveGroup(delta);
		}

		public void MoveItem(int delta)
		{
			var control = (CodePinsControl)Content;
			control.Dispatcher.VerifyAccess();
			control.MoveItem(delta);
		}

		public void NavigateToGroup(int delta)
		{
			var control = (CodePinsControl)Content;
			control.Dispatcher.VerifyAccess();
			control.NavigateToGroup(delta);
		}

		public void NavigateToItem(int delta)
		{
			var control = (CodePinsControl)Content;
			control.Dispatcher.VerifyAccess();
			control.NavigateToItem(delta);
		}
	}

	internal sealed class CodePinsControl : UserControl
	{
		public static CodePinsControl Instance { get; private set; }
		private readonly PinStore Store = new();
		public PinDocument Doc { get; private set; }
		private readonly ObservableCollection<PinDocument> History = new();
		private readonly DispatcherTimer _timerMonitorCurrent;

		public const int MONITOR_CURRENT_MS = 450;
		public const int MAX_UNDO = 50;

		// Constructor
		public CodePinsControl()
		{
			Doc = Store.Load();
			Content = new WindowControl();

			_timerMonitorCurrent = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(MONITOR_CURRENT_MS) };
			_timerMonitorCurrent.Tick += (s, e) =>
			{
				Dispatcher.VerifyAccess();
				RefreshCurrent();
			};
			_timerMonitorCurrent.Start();
		}

		#region Add / Remove

		public void ToggleCurrent()
		{
			Dispatcher.VerifyAccess();

			var c = GetCurrentContext();
			if (c == null) return;

			SaveUndo();

			var group = Doc.Groups.FirstOrDefault(g => Same(g.FilePath, c.File) && g.Title == c.Group);
			if (group == null)
			{
				group = new PinGroup
				{
					Title = c.Group,
					Kind = c.GroupKind,
					FilePath = c.File,
					StartLine = c.GroupStartLine,
					StartColumn = c.GroupStartColumn,
				};
				Doc.Groups.Add(group);
			}

			if (c.GroupStartLine > 0)
			{
				group.StartLine = c.GroupStartLine;
				group.StartColumn = c.GroupStartColumn;
			}

			var existing = group.Items.FirstOrDefault(i => i.Title == c.Item && i.Kind == c.ItemKind);
			if (existing != null)
			{
				group.Items.Remove(existing);
				if (group.Items.Count == 0) Doc.Groups.Remove(group);
			}
			else
				group.Items.Add(new PinItem
				{
					Group = group,
					Title = c.Item,
					Kind = c.ItemKind,
					FilePath = c.File,
					StartLine = c.StartLine,
					StartColumn = c.StartColumn,
					EndLine = c.EndLine,
					EndColumn = c.EndColumn,
				});

			Save();
		}

		public void Remove(PinGroup group)
		{
			Dispatcher.VerifyAccess();

			SaveUndo();
			Doc.Groups.Remove(group);
			Save();
		}
		public void Remove(PinItem item)
		{
			Dispatcher.VerifyAccess();

			SaveUndo();
			item.Group.Items.Remove(item);
			Save();
		}

		#endregion

		#region Reorder

		public void MoveGroup(int delta)
		{
			Dispatcher.VerifyAccess();

			var ix = Doc.Groups.IndexOf(CurrentGroup);
			if (ix == -1)
			{
				MessageBox.Show("No current Group!");
				return;
			}
			Move(Doc.Groups, ix, delta);
		}

		public void MoveItem(int delta)
		{
			var ix = CurrentGroup?.Items.IndexOf(CurrentItem) ?? -1;
			if (ix == -1)
			{
				MessageBox.Show("No current Item!");
				return;
			}

			Move(CurrentGroup.Items, ix, delta);
		}

		private void Move<T>(ObservableCollection<T> list, int ix, int delta)
		{
			Dispatcher.VerifyAccess();

			var to = ix + delta;
			if (to >= list.Count) to = list.Count - 1;
			if (to < 0) to = 0;

			if (ix == to) return; // alr

			SaveUndo();
			
			var v = list[ix];
			list.RemoveAt(ix);
			list.Insert(to, v);
			
			Save();
		}

		public void NavigateToGroup(int delta)
		{
			Dispatcher.VerifyAccess();

			var ix = Doc.Groups.IndexOf(CurrentGroup);
			if (ix == -1)
			{
				MessageBox.Show("No current Group!");
				return;
			}

			ix += delta;
			if (ix >= Doc.Groups.Count) ix = Doc.Groups.Count - 1;
			if (ix < 0) ix = 0;
			if (ix <= 0 || ix >= Doc.Groups.Count) return; // n2d

			NavigateTo(Doc.Groups[ix - 1]);
		}

		public void NavigateToItem(int delta)
		{
			Dispatcher.VerifyAccess();

			var ix = CurrentGroup?.Items.IndexOf(CurrentItem) ?? -1;
			if (ix == -1)
			{
				MessageBox.Show("No current Item!");
				return;
			}

			ix += delta;
			if (ix >= CurrentGroup.Items.Count) ix = CurrentGroup.Items.Count - 1;
			if (ix < 0) ix = 0;
			if (ix <= 0 || ix >= CurrentGroup.Items.Count) return; // n2d
			if (ix == 0) return; // min

			NavigateTo(CurrentGroup.Items[ix - 1]);
		}

		#endregion

		#region History

		private void SaveUndo()
		{
			History.Add(JsonConvert.DeserializeObject<PinDocument>(JsonConvert.SerializeObject(Doc)));
			while (History.Count > MAX_UNDO) History.RemoveAt(0);
		}

		public void Undo()
		{
			Dispatcher.VerifyAccess();

			if (History.Count == 0) return;
			var d = History.Last();
			History.Remove(d);
			for (var gx = 0; gx < d.Groups.Count; gx++)
			{
				var sg = d.Groups[gx];
				var dg = Doc.Groups.Skip(gx).IndexOf(x => x.Title == sg.Title);
				if (dg == -1) Doc.Groups.Insert(gx, sg);
				else
				{
					var tg = Doc.Groups[gx + dg];
					if (dg != 0) Doc.Groups.Move(gx, gx + dg);
					sg.CopyTo(tg);
					for (var ix = 0; ix < sg.Items.Count; ix++)
					{
						var si = sg.Items[ix];
						var di = sg.Items.Skip(ix).IndexOf(x => x.Title == sg.Title);
						if (di == -1) sg.Items.Insert(ix, si);
						else
						{
							if (di != 0) sg.Items.Move(ix, ix + di);
							si.CopyTo(sg.Items[ix]);
						}
					}
					while (tg.Items.Count > sg.Items.Count) tg.Items.RemoveAt(sg.Items.Count);
				}
			}
			while (Doc.Groups.Count > d.Groups.Count) Doc.Groups.RemoveAt(d.Groups.Count);

			Save();
		}

		#endregion

		#region Save / Load

		private void Save()
		{
			try
			{
				Store.Save(Doc);
			}
			catch (Exception ex)
			{
				Debug.WriteLine(ex);
				MessageBox.Show(ex.Message);
			}
		}

		#endregion

		#region Helpers

		private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

		public void PickColor(PinGroupControl group)
		{
			PickColor(group.Color, c => group.Color = c);
		}
		public void PickColor(PinItemControl item)
		{
			PickColor(item.Color, c => item.Color = c);
		}
		private void PickColor(System.Drawing.Color old, Action<System.Drawing.Color> set)
		{
			Dispatcher.VerifyAccess();
			var dlg = new System.Windows.Forms.ColorDialog();
			try
			{
				dlg.Color = old;
			}
			catch { }
			if (dlg.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
			try
			{
				SaveUndo();

				set(dlg.Color);

				Save();
				//Render();
			}
			catch (Exception ex)
			{
				MessageBox.Show(ex.Message);
			}
		}

		#endregion

		#region Navigation

		public DTE Dte
		{
			get
			{
				Dispatcher.VerifyAccess();
				return Package.GetGlobalService(typeof(DTE)) as DTE;
			}
		}
		public void RunOnUI(Action action)
		{
			Dispatcher.VerifyAccess();
			action();
		}

		public void NavigateTo(PinGroup group)
		{
			Dispatcher.VerifyAccess();

			CurrentGroup = group;
			CurrentItem = null;

			Navigate(group, null);
		}

		public void NavigateTo(PinItem item)
		{
			Dispatcher.VerifyAccess();

			CurrentGroup = item.Group;
			CurrentItem = item;

			Navigate(item.Group, item);
		}

		private void Navigate(PinGroup g, PinItem? i)
		{
			Dispatcher.VerifyAccess();

			try
			{
				var d = Dte;
				if (d == null || g == null) return;

				dynamic doc = null;

				var documents = ((dynamic)d).Documents;

				foreach (var item in documents)
				{
					if (Same((string)item.FullName, g.FilePath))
					{
						doc = item;
						break;
					}
				}

				if (doc == null)
				{
					var itemOperations = ((dynamic)d).ItemOperations;
					var window = itemOperations.OpenFile(g.FilePath);
					doc = window.Document;
				}

				int line;
				int column;

				if (i != null)
				{
					line = i.StartLine;
					column = i.StartColumn;
				}
				else if (g.StartLine > 0)
				{
					line = g.StartLine;
					column = g.StartColumn;
				}
				else
				{
					var firstItem = g.Items.FirstOrDefault();
					line = firstItem?.StartLine ?? 1;
					column = firstItem?.StartColumn ?? 1;
				}

				doc.Activate();

				var sel = (TextSelection)doc.Selection;
				sel.MoveToLineAndOffset(
					Math.Max(1, line),
					Math.Max(1, column));
			}
			catch (Exception ex)
			{
				MessageBox.Show(ex.Message);
			}
		}

		private string CurrentFile()
		{
			Dispatcher.VerifyAccess();

			try
			{
				var d = Dte;
				if (d == null) return null;

				var doc = ((dynamic)d).ActiveDocument;
				return doc == null ? null : (string)doc.FullName;
			}
			catch
			{
				return null;
			}
		}

		private sealed class Context
		{
			// Общие сведения
			public string File;
			public string Language;
			public string Namespace;

			// Группа (класс C# или корневой узел XAML)
			public string Group;
			public string GroupKind;
			public string GroupNodeName;
			public string GroupNodeId;

			public int GroupStartLine;
			public int GroupStartColumn;

			// Элемент (метод, свойство или узел XAML)
			public string Item;
			public string ItemKind;
			public string MemberName;
			public string MemberKind;
			public string Signature;

			public string NodeName;
			public string NodeId;

			// Координаты элемента
			public int StartLine;
			public int StartColumn;
			public int EndLine;
			public int EndColumn;

			// C#
			public string ClassName;
		}

		private Context GetCurrentContext()
		{
			Dispatcher.VerifyAccess();

			try
			{
				var d = Dte;
				if (d == null) return null;

				dynamic activeDocument = ((dynamic)d).ActiveDocument;
				if (activeDocument == null) return null;

				Document doc = activeDocument as Document;
				if (doc == null) return null;

				var sel = doc.Selection as TextSelection;
				if (sel == null) return null;

				int line = sel.ActivePoint.Line;
				int col = sel.ActivePoint.LineCharOffset;

				string ext = Path.GetExtension(doc.FullName).ToLowerInvariant();

				if (ext == ".xaml")
					return XamlContext(doc, line, col);

				var point = sel.ActivePoint;
				var codeModel = doc.ProjectItem.FileCodeModel;

				if (codeModel == null) return null;

				CodeElement el = codeModel.CodeElementFromPoint(
					point, vsCMElement.vsCMElementFunction);

				if (el == null)
					el = codeModel.CodeElementFromPoint(
						point, vsCMElement.vsCMElementProperty);

				if (el == null) return null;

				// Ищем ближайший родительский класс или структуру.
				CodeElement parent = el;

				while (parent != null &&
					   parent.Kind != vsCMElement.vsCMElementClass &&
					   parent.Kind != vsCMElement.vsCMElementStruct)
				{
					parent = parent.Collection?.Parent as CodeElement;
				}

				if (parent == null) return null;

				var groupStart = parent.StartPoint;
				var start = el.StartPoint;
				var end = el.EndPoint;

				var fn = el as CodeFunction;
				var prop = el as CodeProperty;

				// Получаем Namespace.
				string namespaceName = null;

				CodeElement ancestor = parent;

				while (ancestor != null)
				{
					var ns = ancestor as CodeNamespace;

					if (ns != null)
					{
						namespaceName = ns.FullName;
						break;
					}

					ancestor = ancestor.Collection?.Parent as CodeElement;
				}

				// Получаем сигнатуру метода.
				string signature = null;

				if (fn != null)
				{
					var parameters = new List<string>();

					foreach (CodeParameter parameter in fn.Parameters)
					{
						string parameterType = parameter.Type?.AsString ?? "?";
						parameters.Add(parameterType);
					}

					signature = fn.Name + "(" +
								string.Join(", ", parameters) + ")";
				}
				else if (prop != null)
				{
					signature = prop.Name;
				}

				bool isStruct =
					parent.Kind == vsCMElement.vsCMElementStruct;

				return new Context
				{
					// Общие сведения
					File = doc.FullName,
					Language = "CSharp",
					Namespace = namespaceName,

					// Группа
					Group = parent.Name,
					GroupKind = isStruct ? "СТРУКТУРА" : "КЛАСС",
					ClassName = parent.Name,

					GroupStartLine = groupStart.Line,
					GroupStartColumn = groupStart.LineCharOffset,

					// Элемент
					Item = el.Name + (fn != null ? "()" : ""),
					ItemKind = fn != null ? "ФУНКЦИЯ" : "СВОЙСТВО",

					MemberName = el.Name,
					MemberKind = fn != null ? "Function" : "Property",
					Signature = signature,

					// Координаты
					StartLine = start.Line,
					StartColumn = start.LineCharOffset,
					EndLine = end.Line,
					EndColumn = end.LineCharOffset
				};
			}
			catch
			{
				return null;
			}
		}
		private Context XamlContext(Document doc, int line, int col)
		{
			Dispatcher.VerifyAccess();

			try
			{
				var text = File.ReadAllText(doc.FullName);
				var lines = text.Split('\n');
				var stack = new List<Tuple<string, int, int>>();
				for (int n = 0; n < Math.Min(line, lines.Length); n++)
				{
					string ln = lines[n];
					foreach (Match m in Regex.Matches(ln, @"<\s*(/)?\s*([\w:.\-]+)[^>]*?( /)?\s*>"))
					{
						bool close = m.Groups[1].Success;
						string tag = m.Groups[2].Value;
						bool self = m.Groups[3].Success || m.Value.EndsWith("/>");
						if (close)
						{
							int ix = stack.FindLastIndex(x => x.Item1 == tag);
							if (ix >= 0) stack.RemoveRange(ix, stack.Count - ix);
						}
						else if (!self) stack.Add(Tuple.Create(tag, n + 1, m.Index + 1));
					}
				}

				if (stack.Count == 0) return null;
				var node = stack[stack.Count - 1];
				var parent = stack.Count > 1 ? stack[stack.Count - 2] : node;
				var root = stack[0];

				return new Context
				{
					File = doc.FullName,
					Group = Path.GetFileName(doc.FullName),
					GroupKind = "ФАЙЛ",
					GroupStartLine = root.Item2,
					GroupStartColumn = root.Item3,
					Item = node.Item1,
					ItemKind = "XAML-ЭЛЕМЕНТ",
					StartLine = node.Item2,
					StartColumn = node.Item3,
					EndLine = line,
					EndColumn = col
				};
			}
			catch
			{
				return null;
			}
		}

		#endregion

		#region Monitor Current

		private PinGroup CurrentGroup
		{
			get;
			set
			{
				if (field == value) return;
				field?.Control?.IsCurrent = false;
				field = value;
				field?.Control?.IsCurrent = true;
			}
		}

		private PinItem CurrentItem
		{
			get;
			set
			{
				if (field == value) return;
				field?.Control?.IsCurrent = false;
				field = value;
				field?.Control?.IsCurrent = true;
			}
		}

		private void RefreshCurrent()
		{
			Dispatcher.VerifyAccess();

			var c = GetCurrentContext();
			if (c == null) return;

			CurrentGroup = Doc.Groups.FirstOrDefault(x => Same(x.FilePath, c.File) && x.Title == c.Group);
			CurrentItem = CurrentGroup?.Items.FirstOrDefault(x => x.Title == c.Item);
		}

		#endregion

	}
}
