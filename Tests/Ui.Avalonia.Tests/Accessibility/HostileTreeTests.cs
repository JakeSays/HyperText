using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Automation.Peers;
using Avalonia.Threading;
using HyperText.Ui.Avalonia.Tests.Viewer;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Accessibility;

// Messages that try to block a screen reader
public sealed class HostileTreeTests
{
    // Far more than the elements need, but far less than an algorithm that visits everything again
    // on each level
    private static readonly TimeSpan MaximumTime = TimeSpan.FromSeconds(10);

    [Theory]
    [InlineData("<blockquote>a", 5000, "", 0)]
    [InlineData("<div role=group aria-label=a>a", 5000, "", 0)]
    [InlineData("<a href=x title=a><i>", 5000, "", 0)]
    [InlineData("<table border=1 summary=a><tr><td>a", 500, "", 0)]
    [InlineData("<div style='display: contents'>", 500, "<p>a", 10000)]
    [InlineData("<div style='display: contents'>", 400, "<div style='display: contents'><p>a</p></div>", 5000)]
    [InlineData("<span>a<div style='display: contents'>b", 250, "", 0)]
    [InlineData("<div id=a aria-labelledby=a>", 100, "<a href=x aria-labelledby=a>b</a>", 500)]
    [InlineData("<h1>", 1, "<i title=a></i>", 10000)]
    [InlineData("<table border=1>", 1, "<tr><th>a<th>a<th>a<td>a", 2000)]
    [InlineData("<ol>", 1, "<li aria-hidden=true>a<li>a", 2000)]
    public Task TreeIsReadyInTime(string start, int startCount, string content, int contentCount)
    {
        var markup = string.Concat(Enumerable.Repeat(start, startCount)) + string.Concat(Enumerable.Repeat(content, contentCount));
        return ViewerWindow.Run(markup, async window =>
        {
            var watch = Stopwatch.StartNew();
            var message = ControlAutomationPeer.CreatePeerForElement(window.Viewer);
            var peers = new List<AutomationPeer> { message };
            for (var i = 0; i < peers.Count; i++)
            {
                peers.AddRange(peers[i].GetChildren());
            }

            Assert.True(peers.Count > 1);
            Assert.True(peers.Sum(static peer => (long)peer.GetName().Length) > 0);
            Assert.True(watch.Elapsed < MaximumTime, $"The elements needed {watch.Elapsed}.");
            await window.Viewer.Load("<p>other");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("other", Assert.Single(message.GetChildren()).GetName());
        });
    }
}
