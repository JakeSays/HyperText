using Avalonia.Threading;
using HyperText.Dom;
using HyperText.Painting.Pages;

namespace HyperText.Controls.Html;

// Changes that the host makes in the displayed document. The page follows with the next layout, or
// earlier if something needs it.
public abstract partial class HtmlControl
{
    private readonly ChangeWatcher _changeWatcher;

    // Whether the document has changes that the page does not display yet.
    private bool _isPageOutdated;

    // Whether the focus, the selection and the like still have to follow the changes.
    private bool _hasNewContent;

    private bool _isReportPending;

    // Whether the host can change the document itself. In the editor, only commands can do this,
    // because the user can undo them.
    private protected virtual bool AllowsHostChanges => false;

    // The page from the last layout, or null before the first one. If the host has changed the
    // document since then, this runs a new layout.
    private protected RenderedPage? CurrentPage
    {
        get
        {
            ShowChanges();
            return _loadedDocument?.Page;
        }
    }

    // Many changes together only need a single layout. Everything that the user does calls this
    // first, because it relates to the new page.
    private protected void ShowChanges()
    {
        if (!_isPageOutdated || _loadedDocument is not { } loadedDocument)
        {
            return;
        }

        UpdateLayout();
        if (_isPageOutdated)
        {
            // The control is hidden or not in a window, so the layout of the window does not
            // include it.
            RefreshPage(loadedDocument, _settings ?? CreateSettings(Bounds.Width));
        }
    }

    // The content can be different after a change by the host, before the next page displays it.
    private protected virtual void OnContentChanging()
    {
    }

    // The page displays the changes of the host now.
    private protected virtual void OnContentChanged()
    {
        RepeatHover();
        if (HasSelection)
        {
            ReportSelection();
        }
    }

    private void WatchDocument(LoadedDocument? previous, LoadedDocument? next)
    {
        previous?.Document.RemoveObserver(_changeWatcher);
        _isPageOutdated = false;
        _hasNewContent = false;
        _pageChangeCount = next?.Document.ChangeCount ?? 0;
        if (AllowsHostChanges)
        {
            next?.Document.AddObserver(_changeWatcher);
        }
    }

    private void OnNodeChanged(Node? node)
    {
        // Neither the document nor the control has any locks.
        VerifyAccess();
        if (!_isReportPending)
        {
            _isReportPending = true;
            Dispatcher.UIThread.Post(ReportChanges);
        }

        // Nobody can see nodes that are not in the document yet.
        if (_isPageOutdated || node is { IsConnected: false })
        {
            return;
        }

        RememberScrollAnchor();
        _isPageOutdated = true;
        _hasNewContent = true;
        UpdatePage();
    }

    // Mutation observers of the host get their reports after the current operation.
    private void ReportChanges()
    {
        _isReportPending = false;
        _loadedDocument?.Document.Microtasks.Run();
    }

    // Runs after a layout, so the events of the control can change the document again.
    private void FollowChanges()
    {
        if (_hasNewContent && !_isPageOutdated)
        {
            _hasNewContent = false;
            OnContentChanged();
        }
    }
}
