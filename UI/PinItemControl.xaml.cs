using CodePins.Model;
using CodePins.UI;
using EnvDTE;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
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

namespace CodePins
{
	/// <summary>
	/// Interaction logic for PinItemControl.xaml
	/// </summary>
	public partial class PinItemControl : UserControl
	{
		public PinItem Item
		{
			get;
			set
			{
				Debug.Assert(field == null);
				Debug.Assert(value != null);
				field = value;
				field.Control = this;
				Update();
			}
		}

		// properties
		public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
			nameof(Text), typeof(string), typeof(PinItemControl), new PropertyMetadata("", OnTextChanged));
		public string Text
		{
			get => (string)GetValue(TextProperty);
			set => SetValue(TextProperty, value);
		}

		private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
		{
			var c = (PinItemControl)d;
			c.Item.Title = c.Text;
		}

		public static readonly DependencyProperty IsHoverProperty = DependencyProperty.Register(
			nameof(IsHover), typeof(bool), typeof(PinItemControl), new PropertyMetadata(false, OnIsHoverChanged));
		public bool IsHover
		{
			get => (bool)GetValue(IsHoverProperty);
			set => SetValue(IsHoverProperty, value);
		}

		private static void OnIsHoverChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
		{
			var c = (PinItemControl)d;
			VisualStateManager.GoToElementState(c.root, c.IsHover ? "HoverOn" : "HoverOff", true);
		}

		public static readonly DependencyProperty IsCurrentProperty = DependencyProperty.Register(
			nameof(IsCurrent), typeof(bool), typeof(PinItemControl), new PropertyMetadata(false, OnIsCurrentChanged));
		public bool IsCurrent
		{
			get => (bool)GetValue(IsCurrentProperty);
			set => SetValue(IsCurrentProperty, value);
		}

		private static void OnIsCurrentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
		{
			var c = (PinItemControl)d;
			VisualStateManager.GoToElementState(c.root, c.IsCurrent ? "CurrentOn" : "CurrentOff", true);
		}

		public static readonly DependencyProperty ColorProperty = DependencyProperty.Register(
			nameof(Color), typeof(System.Drawing.Color), typeof(PinItemControl), new PropertyMetadata(System.Drawing.Color.WhiteSmoke, OnColorChanged));

		public System.Drawing.Color Color
		{
			get => (System.Drawing.Color)GetValue(ColorProperty);
			set => SetValue(ColorProperty, value);
		}

		private static void OnColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
		{
			var c = (PinItemControl)d;
			c.Item.Color = c.Color.ToHtml();
			c.Brush = new SolidColorBrush(c.Color.ToMediaColor());
		}

		public static readonly DependencyProperty BrushProperty = DependencyProperty.Register(
			nameof(Brush), typeof(Brush), typeof(PinItemControl), new PropertyMetadata(Brushes.WhiteSmoke));

		public Brush Brush
		{
			get => (Brush)GetValue(BrushProperty);
			private set => SetValue(BrushProperty, value);
		}

		public void Update()
		{
			Text = Item.Title;
			Color = Item.Color.FromHtml();
		}

		// handlers
		private void Clr_OnClick(object sender, RoutedEventArgs e) => CodePinsControl.Instance.PickColor(this);
		private void Del_OnClick(object sender, RoutedEventArgs e) => CodePinsControl.Instance.Remove(Item);
		private void PinItemControl_OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e) => CodePinsControl.Instance.NavigateTo(Item);
		private void PinItemControl_OnMouseEnter(object sender, MouseEventArgs e) => IsHover = true;
		private void PinItemControl_OnMouseLeave(object sender, MouseEventArgs e) => IsHover = false;

		// constructor
		public PinItemControl(PinItem item)
		{
			InitializeComponent();
		}
	}
}
