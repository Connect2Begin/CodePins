using CodePins.Model;
using CodePins.UI;
using EnvDTE;
using Microsoft.VisualStudio.Shell;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Runtime.Remoting.Contexts;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Path = System.IO.Path;
using TextSelection = EnvDTE.TextSelection;

namespace CodePins
{
	/// <summary>
	/// Interaction logic for WindowControl.xaml
	/// </summary>
	public partial class WindowControl : UserControl
	{
		public readonly ObservableCollection<PinGroup> Groups = [];

		// handlers
		private void Undo_OnClick(object sender, RoutedEventArgs e)
		{
			Dispatcher.VerifyAccess();

			CodePinsControl.Instance.Undo();
		}

		private void Toggle_OnClick(object sender, RoutedEventArgs e)
		{
			Dispatcher.VerifyAccess();
			
			CodePinsControl.Instance.ToggleCurrent();
		}

		// constructor
		public WindowControl()
		{
			InitializeComponent();

			foreach (var g in CodePinsControl.Instance.Doc.Groups)
				Groups.Add(g);
			groups.ItemsSource = Groups;
		}
	}
}
