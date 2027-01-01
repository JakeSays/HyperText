using System;
using System.Threading.Tasks;
using HyperText.Ui.Common.Editor;
using HyperText.Ui.Common.Email;
using HyperText.Ui.Common.Tests.Hosting;
using Xunit;

namespace HyperText.Ui.Common.Tests.Email;

// The mail editor with a toolkit that only exists in memory
public sealed class EmailControllerTests
{
    [Fact]
    public Task ReplyContainsOriginal()
    {
        return Run(static async window =>
        {
            var controller = window.Controller;
            await controller.StartReply("<p>original</p>", "Someone wrote:");
            window.Type("new text");
            Assert.True(await controller.SetSignature("<p>signature</p>"));
            Assert.DoesNotContain("original", controller.GetPlainText(false), StringComparison.Ordinal);
            Assert.Contains("> original", controller.GetPlainText(true), StringComparison.Ordinal);
            var message = controller.CreateMessage()!;
            Assert.Contains("signature", message.PlainText, StringComparison.Ordinal);
            Assert.Contains("blockquote", message.Html, StringComparison.Ordinal);
        });
    }

    // The defaults are different, because email has its own habits.
    [Fact]
    public Task DefaultsDifferFromGeneralEditor()
    {
        return Run(static window =>
        {
            var editor = new EditorController(window.Host);
            Assert.False(editor.UseCiteQuotes);
            Assert.True(editor.UseCustomCursors);
            Assert.True(window.Controller.UseCiteQuotes);
            Assert.False(window.Controller.UseCustomCursors);
            return Task.CompletedTask;
        });
    }

    private static Task Run(Func<MemoryWindow<EmailController>, Task> test)
    {
        return ControllerThread.Run(() => test(new MemoryWindow<EmailController>(static host => new EmailController(host) { CheckSpelling = false })));
    }
}
