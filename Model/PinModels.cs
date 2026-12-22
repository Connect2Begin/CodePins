using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Net.NetworkInformation;
using System.Windows;

namespace CodePins.Model
{
    public sealed class PinGroup : PinElement
	{
		public ObservableCollection<PinItem> Items { get; set; } = [];
		
		[JsonIgnore] public PinGroupControl? Control { get; set; }
    }
    public sealed class PinItem : PinElement
	{
        [JsonIgnore] public PinGroup Group { get; set; }
        [JsonIgnore] public PinItemControl? Control { get; set; }
    }

    public class PinElement
    {
	    public string Id { get; set; } //  = Guid.NewGuid().ToString("N");
		public string Title { get; set; }
	    public string Kind { get; set; }
	    public string Color { get; set; }

	    public string Language { get; set; }
	    public string Namespace { get; set; }
	    public string ClassName { get; set; }
	    public string MemberName { get; set; }
	    public string MemberKind { get; set; }
	    public string Signature { get; set; }

	    public string NodeName { get; set; }
	    public string NodeId { get; set; }

	    public string FilePath { get; set; }

	    public int StartLine { get; set; }
	    public int StartColumn { get; set; }
	    public int EndLine { get; set; }
	    public int EndColumn { get; set; }

	    public void CopyTo(PinElement target)
	    {
		    target.Id = Id;
		    target.Title = Title;
		    target.Kind = Kind;
		    target.Color = Color;
		    target.Language = Language;
		    target.Namespace = Namespace;
		    target.ClassName = ClassName;
		    target.MemberName = MemberName;
		    target.MemberKind = MemberKind;
		    target.Signature = Signature;
		    target.NodeName = NodeName;
		    target.NodeId = NodeId;
		    target.FilePath = FilePath;
		    target.StartLine = StartLine;
		    target.StartColumn = StartColumn;
			(target as PinGroup)?.Control?.Update();
			(target as PinItem)?.Control?.Update();
	    }
    }

	public sealed class PinDocument
    {
	    public ObservableCollection<PinGroup> Groups { get; set; } = [];
    }
}
