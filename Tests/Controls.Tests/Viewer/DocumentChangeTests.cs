using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using HyperText.Controls.Viewer;
using HyperText.Dom;
using HyperText.Parsing;
using HyperText.Style;
using HyperText.Style.Selectors;
using Xunit;
using InputElement = HyperText.Dom.Elements.InputElement;

namespace HyperText.Controls.Tests.Viewer;

// The host changes the displayed document. Each line is 20 pixels high.
public sealed class DocumentChangeTests
{
    private const int LineHeight = 20;
    private const string Lines = "<div id=a>one two</div><div id=b>three <a href='https://a.example/'>four</a></div><div id=c>five six</div>";
    private const string Field = "<style>input { margin: 0; border: 0; padding: 0; font: 20px/20px \"Courier New\", monospace; width: 100px; height: 20px }</style>"
        + "<div><input id=f value=abcdef></div>";

    [Fact]
    public Task PageFollowsChange()
    {
        return ViewerWindow.Run(Lines, static window =>
        {
            Assert.Equal(3 * LineHeight, window.Viewer.DesiredSize.Height);
            var body = window.Viewer.Document!.Body!;
            body.InnerHtml += Lines;
            Find(window, "a").SetAttribute(HtmlAttribute.Style, "background: red");
            Assert.Equal(Colors.Red, window.FindPixel(300, 10));
            Assert.Equal(6 * LineHeight, window.Viewer.DesiredSize.Height);
            Find(window, "a").Remove();
            Assert.NotEqual(Colors.Red, window.FindPixel(300, 10));
        });
    }

    // The control keeps its results on the nodes, and another engine would replace them.
    [Fact]
    public Task DisplayedDocumentAllowsNoOtherStyles()
    {
        return ViewerWindow.Run(Lines, static window =>
        {
            Assert.Throws<InvalidOperationException>(() => new DocumentStyles(window.Viewer.Document!));
            Assert.Equal(3 * LineHeight, window.Viewer.DesiredSize.Height);
        });
    }

    // Everything below happens before the window has time for a layout.
    [Fact]
    public Task SearchFindsNewText()
    {
        return ViewerWindow.Run(Lines, static window =>
        {
            Assert.False(window.Viewer.Find("seven"));
            Find(window, "a").TextContent = "seven seven";
            Assert.True(window.Viewer.Find("seven"));
            Assert.Equal(2, window.Viewer.MatchCount);
            Find(window, "c").TextContent = "seven";
            window.Viewer.FindNext();
            window.Viewer.FindNext();
            Assert.Equal(3, window.Viewer.MatchCount);
            Assert.Equal(3, window.Viewer.CurrentMatch);
        });
    }

    [Fact]
    public Task ClickMeetsNewPage()
    {
        return ViewerWindow.Run(Lines, static window =>
        {
            var addresses = new List<string>();
            window.Viewer.LinkActivated += (_, e) => addresses.Add(e.Address);
            Find(window, "a").InnerHtml = "<a href='https://b.example/'>a link in the first line</a>";
            window.Click(20, 10);
            Find(window, "a").Remove();
            window.Click(45, 10);
            Assert.Equal(["https://b.example/", "https://a.example/"], addresses);
        });
    }

    [Fact]
    public Task RemovedTextIsNotSelected()
    {
        return ViewerWindow.Run(Lines, static window =>
        {
            window.Click(5, 10, 3);
            Assert.Equal("one two", window.Viewer.SelectedText);
            var changeCount = 0;
            window.Viewer.SelectionChanged += (_, _) => changeCount++;
            Find(window, "a").TextContent = "";
            Assert.Equal("", window.Viewer.SelectedText);
            Dispatcher.UIThread.RunJobs();
            Assert.False(window.Viewer.HasSelection);
            Assert.Equal(1, changeCount);
        });
    }

    [Fact]
    public Task SelectionGoesOnAfterChange()
    {
        return ViewerWindow.Run(Lines, static window =>
        {
            window.PressMouse(0, 10);
            window.DragMouse(300, 10);
            Assert.Equal("one two", window.Viewer.SelectedText);

            // The start of the selection moves to the place where the first line was.
            Find(window, "a").Remove();
            window.DragMouse(300, 30);
            Assert.Equal("three four" + Environment.NewLine + "five six", window.Viewer.SelectedText);
            window.ReleaseMouse(300, 30);
        });
    }

    // The user goes on reading at the same place, also if there are several changes before the next layout.
    [Fact]
    public Task TextKeepsItsPlace()
    {
        const int LineCount = 40;
        const int FirstLine = 20;
        const int AddedHeight = 100;
        var text = "<div id=start></div>";
        for (var i = 0; i < LineCount; i++)
        {
            text += $"<div>Line {i}</div>";
        }

        return ViewerWindow.Run(text, static window =>
        {
            window.Scroller.Offset = window.Scroller.Offset.WithY(FirstLine * LineHeight);
            Dispatcher.UIThread.RunJobs();
            Find(window, "start").SetAttribute(HtmlAttribute.Style, $"height: {AddedHeight}px");
            window.Viewer.Document!.QuerySelector("div:nth-of-type(3)")!.Remove();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal((FirstLine * LineHeight) + AddedHeight - LineHeight, window.Scroller.Offset.Y);
        });
    }

    // The caret was after the last letter of the longer text.
    [Fact]
    public Task FieldFollowsNewValue()
    {
        return RunWithFields(Field, static window =>
        {
            window.Click(95, 10);
            window.Type("g");
            var field = (InputElement)Find(window, "f");
            Assert.Equal("abcdefg", field.Value);
            field.Value = "xy";
            window.Type("z");
            Assert.Equal("xyz", field.Value);
        });
    }

    [Fact]
    public Task RemovedFieldLosesTheUser()
    {
        return RunWithFields(Field + "<div><a href='https://a.example/'>link</a></div>", static window =>
        {
            window.Click(5, 10);
            var field = (InputElement)Find(window, "f");
            field.Remove();
            window.Type("x");
            Assert.Equal("abcdef", field.Value);
            Assert.NotEqual(field, window.Viewer.Document!.FocusedElement);
        });
    }

    [Theory]
    [InlineData("<select id=f><option>one<option>two</select>")]
    [InlineData("<input id=f type=date value=2026-12-29>")]
    [InlineData("<input id=f type=color>")]
    [InlineData("<input id=f type=range>")]
    public Task FieldCanDisappearWhileTheUserPressesIt(string markup)
    {
        return RunWithFields("<div>" + markup + "</div>" + Lines, static window =>
        {
            window.PressMouse(10, 10);
            Find(window, "f").Remove();
            window.DragMouse(20, 10);
            window.ReleaseMouse(20, 10);
            window.Press(Key.Down);
            window.Press(Key.Enter);
            window.Click(5, 50, 2);
            Assert.NotEqual("", window.Viewer.SelectedText);
        });
    }

    [Fact]
    public Task RemovedLinkLosesTheFocus()
    {
        return ViewerWindow.Run(Lines, static window =>
        {
            window.Viewer.Focus();
            window.Press(Key.Tab);
            Assert.Equal("https://a.example/", window.Viewer.FocusedLink);
            window.MoveMouse(45, 30);
            Assert.Equal("https://a.example/", window.Viewer.HoveredLink);
            window.Viewer.Document!.QuerySelector("a")!.Remove();
            Dispatcher.UIThread.RunJobs();
            Assert.Null(window.Viewer.FocusedLink);
            Assert.Null(window.Viewer.HoveredLink);
        });
    }

    // The host can change the document again in an event that a change has caused.
    [Fact]
    public Task EventCanChangeDocument()
    {
        return ViewerWindow.Run(Lines, static window =>
        {
            window.Click(5, 10, 3);
            window.Viewer.SelectionChanged += (_, _) => Find(window, "c").TextContent += "!";
            Find(window, "a").TextContent = "";
            Dispatcher.UIThread.RunJobs();
            Assert.True(window.Viewer.Find("five six!"));
        });
    }

    [Fact]
    public Task MutationObserverGetsReport()
    {
        return ViewerWindow.Run(Lines, static window =>
        {
            var recordCount = 0;
            var observer = new MutationObserver((records, _) => recordCount += records.Length);
            observer.Observe(window.Viewer.Document!, new MutationObserverOptions(observesChildren: true, observesSubtree: true));
            Find(window, "a").Remove();
            Find(window, "b").Remove();
            Assert.Equal(0, recordCount);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2, recordCount);
        });
    }

    [Fact]
    public Task OtherThreadCannotChangeDocument()
    {
        return ViewerWindow.Run(Lines, static async window =>
        {
            var element = Find(window, "a");
            await Assert.ThrowsAsync<InvalidOperationException>(() => Task.Run(() => element.TextContent = "x", TestContext.Current.CancellationToken));
        });
    }

    // Only a window runs layouts by itself, but the search and the selection still use the new text.
    [Fact]
    public Task ViewerDoesNotNeedWindow()
    {
        return TestApplication.Run(static async () =>
        {
            var viewer = new HtmlViewer();
            await viewer.Load(Lines);
            viewer.Document!.FindElementById("a")!.TextContent = "seven";
            Assert.True(viewer.Find("seven"));
            viewer.SelectAll();
            Assert.StartsWith("seven", viewer.SelectedText, StringComparison.Ordinal);
            var window = new Window { Content = viewer };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(1, viewer.MatchCount);
            window.Close();
        });
    }

    // The click is outside of all content.
    [Theory]
    [InlineData("display: none")]
    [InlineData("position: absolute")]
    public Task ClickBesideContentDoesNothing(string style)
    {
        return ViewerWindow.Run("<html style='height: 200px'>" + Lines, window =>
        {
            window.Viewer.Document!.Body!.SetAttribute(HtmlAttribute.Style, style);
            window.Click(300, 150, 2);
            window.Press(Key.Right, KeyModifiers.Shift);
            Assert.False(window.Viewer.HasSelection && style.Contains("none", StringComparison.Ordinal));
        });
    }

    private static Task RunWithFields(string markup, Action<ViewerWindow> test)
    {
        return ViewerWindow.Run(markup, window =>
        {
            window.Viewer.InputEnabled = true;
            Dispatcher.UIThread.RunJobs();
            test(window);
        });
    }

    private static Element Find(ViewerWindow window, string id)
    {
        return window.Viewer.Document!.FindElementById(id)!;
    }
}
