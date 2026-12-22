using System;
using System.IO;
using System.Windows;
using Newtonsoft.Json;

namespace CodePins.Model
{
	public sealed class PinStore
	{
		private readonly string _path =
			Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CodePins",
				"pins.json");

		public PinDocument Load()
		{
			try
			{
				if (File.Exists(_path))
				{
					var doc = JsonConvert.DeserializeObject<PinDocument>(File.ReadAllText(_path)) ?? new PinDocument();
					foreach (var g in doc.Groups)
						foreach (var i in g.Items)
							i.Group = g;
				}
			}
			catch(Exception ex)
			{
				MessageBox.Show(ex.Message);
			}
			return new PinDocument();
		}

		public void Save(PinDocument doc)
		{
			Directory.CreateDirectory(Path.GetDirectoryName(_path));
			var tmp = _path + ".tmp";
			File.WriteAllText(tmp, JsonConvert.SerializeObject(doc, Formatting.Indented));

			if (File.Exists(_path)) File.Replace(tmp, _path, null);
			else File.Move(tmp, _path);
		}
	}
}
