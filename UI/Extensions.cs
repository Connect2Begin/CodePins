using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CodePins
{
	public static partial class Extensions
	{
		public static int IndexOf<T>(this IEnumerable<T> coll, Func<T, bool> match)
		{
			var ix = 0;
			foreach (var i in coll)
			{
				if (match(i)) return ix;
				else ix++;
			}

			return -1;
		}
		public static System.Windows.Media.Color ToMediaColor( this System.Drawing.Color color)
		{
			return System.Windows.Media.Color.FromArgb(
				color.A, color.R, color.G, color.B);
		}

		public static System.Drawing.Color ToDrawingColor( this System.Windows.Media.Color color)
		{
			return System.Drawing.Color.FromArgb(
				color.A, color.R, color.G, color.B);
		}

		public static string ToHtml(this System.Windows.Media.Color color)
		{
			return System.Drawing.ColorTranslator.ToHtml(color.ToDrawingColor());
		}
		public static string ToHtml(this System.Drawing.Color color)
		{
			return System.Drawing.ColorTranslator.ToHtml(color);
		}
		public static System.Drawing.Color FromHtml(this string color)
		{
			return System.Drawing.ColorTranslator.FromHtml(color);
		}
	}
}
