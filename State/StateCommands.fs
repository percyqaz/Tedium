namespace Tedium

open System
open System.Runtime.CompilerServices

type StateCommands =

    [<Extension>]
    static member Exit(state: State) : unit = state.Running <- false

    [<Extension>]
    static member Echo(state: State, args: string) : unit = state.StatusLine <- args

    [<Extension>]
    static member Alias(state: State, args: string) : unit =
        let split = args.Split("=", 2, StringSplitOptions.TrimEntries)
        let source, target = split.[0], if split.Length > 1 then split.[1] else ""

        if source.Length > 0 && target.Length > 0 && source <> target then
            state.Keymap.Alias(source, target)
            state.StatusLine <- "Binding set."
        else
            state.StatusLine <- "Invalid binding."

    [<Extension>]
    static member BindCommand(state: State, args: string) : unit =
        let split = args.Split("=", 2, StringSplitOptions.TrimEntries)
        let source, target = split.[0], if split.Length > 1 then split.[1] else ""

        if source.Length > 0 && target.Length > 0 && source <> target then
            state.Keymap.AliasCommand(source, target)
            state.StatusLine <- "Binding set."
        else
            state.StatusLine <- "Invalid binding."

    [<Extension>]
    static member BindShellCommand(state: State, args: string) : unit =
        let split = args.Split("=", 2, StringSplitOptions.TrimEntries)
        let source, target = split.[0], if split.Length > 1 then split.[1] else ""

        if source.Length > 0 && target.Length > 0 && source <> target then
            state.Keymap.AliasCommand(source, "!" + target)
            state.StatusLine <- "Binding set."
        else
            state.StatusLine <- "Invalid binding."

    [<Extension>]
    static member NavigateUp(state: State) : unit =
        match state.Mode with
        | Mode.Normal nm -> nm.NavigateUp()
        | Mode.Search sm -> sm.NavigateUp()
        | Mode.GlobalSearch sm -> sm.NavigateUp()
        | Mode.Calendar cm -> cm.NavigateUp()

    [<Extension>]
    static member NavigateDown(state: State) : unit =
        match state.Mode with
        | Mode.Normal nm -> nm.NavigateDown()
        | Mode.Search sm -> sm.NavigateDown()
        | Mode.GlobalSearch sm -> sm.NavigateDown()
        | Mode.Calendar cm -> cm.NavigateDown()

    [<Extension>]
    static member NavigateRight(state: State) : unit =
        match state.Mode with
        | Mode.Normal nm -> nm.NavigateRight()
        | Mode.Search sm -> sm.NavigateRight()
        | Mode.GlobalSearch _ -> state.Open()
        | Mode.Calendar cm -> cm.NavigateRight()

    [<Extension>]
    static member NavigateLeft(state: State) : unit =
        match state.Mode with
        | Mode.Normal nm -> nm.NavigateLeft()
        | Mode.Search sm -> sm.NavigateLeft()
        | Mode.GlobalSearch _ -> ()
        | Mode.Calendar cm -> cm.NavigateLeft()

    [<Extension>]
    static member Open(state: State) : unit =
        match state.Mode with
        | Mode.Normal nm -> nm.Open()
        | Mode.Search sm -> sm.Open()
        | Mode.GlobalSearch sm ->
            match sm.Open() with
            | Some nm ->
                state.SearchBuffer.Clear()
                state.Mode <- Mode.Normal(nm)
            | None -> ()
        | Mode.Calendar cm ->
            match cm.Open() with
            | Some nm ->
                state.Mode <- Mode.Normal(nm)
                state.SearchBuffer.Clear()
            | None ->
                if cm.SelectedDay.Items.Length > 0 then
                    cm.Selection <- Some(0)

    [<Extension>]
    static member Close(state: State) : unit =
        match state.Mode with
        | Mode.Normal nm ->
            if not(nm.Close()) then
                state.Running <- false
        | Mode.Search sm ->
            if not(sm.Close()) then
                state.SearchBuffer.Clear()
                state.Mode <- Mode.Normal(sm.ToNormalMode())
        | Mode.GlobalSearch sm ->
            state.SearchBuffer.Clear()
            state.Mode <- Mode.Normal(sm.ToNormalMode())
        | Mode.Calendar cm ->
            match cm.Selection with
            | Some _ -> cm.Selection <- None
            | None -> state.Mode <- Mode.Normal(cm.ToNormalMode())

    [<Extension>]
    static member MoveUp(state: State) : unit =
        state.MarkDirty()

        match state.Mode with
        | Mode.Normal nm -> nm.MoveUp()
        | Mode.Search sm -> sm.MoveUp()
        | Mode.GlobalSearch _ -> ()
        | Mode.Calendar cm -> cm.MoveUp()

    [<Extension>]
    static member MoveDown(state: State) : unit =
        state.MarkDirty()

        match state.Mode with
        | Mode.Normal nm -> nm.MoveDown()
        | Mode.Search sm -> sm.MoveDown()
        | Mode.GlobalSearch _ -> ()
        | Mode.Calendar cm -> cm.MoveDown()

    [<Extension>]
    static member MoveRight(state: State) : unit =
        state.MarkDirty()

        match state.Mode with
        | Mode.Normal nm -> nm.MoveRight()
        | Mode.Search sm -> sm.MoveRight()
        | Mode.GlobalSearch _ -> ()
        | Mode.Calendar cm -> cm.MoveRight()

    [<Extension>]
    static member MoveLeft(state: State) : unit =
        state.MarkDirty()

        match state.Mode with
        | Mode.Normal nm -> nm.MoveLeft()
        | Mode.Search sm -> sm.MoveLeft()
        | Mode.GlobalSearch _ -> ()
        | Mode.Calendar cm -> cm.MoveLeft()

    [<Extension>]
    static member MarkDone(state: State) : unit =
        state.MarkDirty()
        state.Mode.Selected |> Option.iter _.MarkDone()

        match state.Mode.GithubIssueInfo() with
        | Some ctx ->
            match GitHub.close_issue(ctx) with
            | Ok() -> state.StatusLine <- sprintf "Closed %O" ctx
            | Error reason -> state.StatusLine <- reason
        | None -> ()

    [<Extension>]
    static member UnmarkDone(state: State) : unit =
        state.MarkDirty()
        state.Mode.Selected |> Option.iter _.UnmarkDone()

        match state.Mode.GithubIssueInfo() with
        | Some ctx ->
            match GitHub.reopen_issue(ctx) with
            | Ok() -> state.StatusLine <- sprintf "Reopened %O" ctx
            | Error reason -> state.StatusLine <- reason
        | None -> ()

    [<Extension>]
    static member Delete(state: State) : unit =
        state.MarkDirty()

        match state.Mode with
        | Mode.Normal nm -> nm.Delete()
        | Mode.Search sm -> sm.Delete()
        | Mode.GlobalSearch sm -> sm.Delete()
        | Mode.Calendar cm -> cm.Delete()

    [<Extension>]
    static member Edit(state: State) : unit =
        state.MarkDirty()

        match state.Mode with
        | Mode.Normal nm -> nm.Edit()
        | Mode.Search sm -> sm.Edit()
        | Mode.GlobalSearch sm -> sm.Edit()
        | Mode.Calendar cm -> cm.Edit()

    [<Extension>]
    static member Describe(state: State) : unit =
        state.MarkDirty()

        match state.Mode with
        | Mode.Normal nm -> nm.Describe()
        | Mode.Search sm -> sm.Describe()
        | Mode.GlobalSearch sm -> sm.Describe()
        | Mode.Calendar cm -> cm.Describe()

    [<Extension>]
    static member Rename(state: State) : unit =
        state.MarkDirty()

        match state.Mode with
        | Mode.Normal nm -> nm.Rename()
        | Mode.Search sm -> sm.Rename()
        | Mode.GlobalSearch sm -> sm.Rename()
        | Mode.Calendar cm -> cm.Rename()

    [<Extension>]
    static member Search(state: State) : unit =
        state.SearchBufferFocused <- not state.SearchBufferFocused

    [<Extension>]
    static member ColorTag(state: State, args: string) : unit =
        let split =
            args.Split('=', 2, StringSplitOptions.TrimEntries ||| StringSplitOptions.RemoveEmptyEntries)

        if split.Length < 2 then
            state.StatusLine <- "Requires 2 arguments separated by '='"
        else
            match Tag.TryParse(split.[0]) with
            | false, _ -> state.StatusLine <- "Invalid tag"
            | true, tag ->
                try
                    state.TagColors <- state.TagColors.Add(tag.Label, Convert.ToInt32(split.[1], 16))
                with err ->
                    state.StatusLine <- err.Message

    [<Extension>]
    static member ToggleCalendar(state: State) : unit =
        state.Mode <-
            match state.Mode with
            | Mode.Normal nm -> Mode.Calendar(CalendarMode.FromNormalMode(nm))
            | Mode.Search sm -> Mode.Calendar(CalendarMode.FromNormalMode(sm.ToNormalMode()))
            | Mode.GlobalSearch sm -> Mode.Calendar(CalendarMode.FromNormalMode(sm.ToNormalMode()))
            | Mode.Calendar cm -> Mode.Normal(cm.ToNormalMode())

    [<Extension>]
    static member SyncGitHubIssue(state: State) : unit =
        state.MarkDirty()

        match state.Mode.Selected, state.Mode.GithubInfo() with
        | Some selected, Some ctx ->
            if selected.GetTagValue("gh_prio").IsSome then
                state.SyncGitHubPriorities()
            else
                match GitHub.sync_with_issue(ctx, selected) with
                | Ok reply -> state.StatusLine <- reply
                | Error reason -> state.StatusLine <- reason
        | _ -> ()

    [<Extension>]
    static member SyncGitHubPriorities(state: State) : unit =
        state.MarkDirty()

        let scope =
            match state.Mode with
            | Mode.GlobalSearch sm -> sm.SelectedSearchResult |> Option.map _.Scope
            | Mode.Normal nm -> Some(nm.Scope)
            | Mode.Search sm -> Some(sm.Scope)
            | Mode.Calendar cm -> Some(cm.SelectedCalendarItem |> Option.map _.Scope |> Option.defaultValue cm.Scope)

        match scope with
        | Some scope ->
            match GitHub.update_priorities(scope) with
            | Ok reply -> state.StatusLine <- reply
            | Error reason -> state.StatusLine <- reason
        | _ -> ()

    [<Extension>]
    static member ShowGitHubIssue(state: State) : unit =
        match state.Mode.GithubIssueInfo() with
        | Some ctx ->
            match GitHub.get_issue(ctx) with
            | Ok issue ->
                Console.Clear()
                issue.Print()
                Console.ReadKey(true) |> ignore
            | Error reason -> state.StatusLine <- reason
        | None -> state.StatusLine <- "No repo/issue provided"

    [<Extension>]
    static member DispatchCommand(state: State, command: string) : unit =
        let split = command.Split(" ", 2, StringSplitOptions.TrimEntries)
        let args = if split.Length < 2 then "" else split.[1]

        match split.[0] with
        | "q"
        | "q!"
        | "exit" -> state.Exit()
        | "echo" -> state.Echo(args)
        | "bind" -> state.Alias(args)
        | "bind_c" -> state.BindCommand(args)
        | "bind_s" -> state.BindShellCommand(args)
        | "up" -> state.NavigateUp()
        | "down" -> state.NavigateDown()
        | "left" -> state.NavigateLeft()
        | "right" -> state.NavigateRight()
        | "open" -> state.Open()
        | "close" -> state.Close()
        | "move_up" -> state.MoveUp()
        | "move_down" -> state.MoveDown()
        | "move_right" -> state.MoveRight()
        | "move_left" -> state.MoveLeft()
        | "mark_done" -> state.MarkDone()
        | "unmark_done" -> state.UnmarkDone()
        | "search" -> state.Search()
        | "edit" -> state.Edit()
        | "delete" -> state.Delete()
        | "describe" -> state.Describe()
        | "rename" -> state.Rename()
        | "color_tag" -> state.ColorTag(args)
        | "calendar" -> state.ToggleCalendar()
        | "gh_show" -> state.ShowGitHubIssue()
        | "gh_sync" -> state.SyncGitHubIssue()
        | _ -> state.StatusLine <- sprintf "Unrecognised command '%s'" split.[0]

    [<Extension>]
    static member DispatchMessage(state: State, text: string) : unit =

        let inline parse_and_toggle_tag () =
            state.MarkDirty()

            match Tag.TryParse(text) with
            | true, tag -> state.Mode.Selected |> Option.iter _.ToggleTag(tag)
            | false, _ -> ()

        let inline parse_and_add_item () : unit =
            let data = TodoItemParser.ParseLines([ text ]).ToTodoFile("")

            match data.Items |> Seq.tryExactlyOne with
            | Some new_item ->
                state.MarkDirty()

                match state.Mode with
                | Mode.Normal nm -> nm.InsertNewItem(new_item)
                | Mode.Search sm -> sm.InsertNewItem(new_item)
                | Mode.GlobalSearch _ -> state.StatusLine <- "Adding items not supported in this view"
                | Mode.Calendar cm -> cm.InsertNewItem(new_item)
            | None -> ()

        if text.StartsWith(':') then state.DispatchCommand(text.Substring(1))
        elif text.StartsWith('*') then parse_and_add_item()
        elif text.StartsWith('@') then parse_and_toggle_tag()
        else state.StatusLine <- sprintf "Unrecognised input: %s" text
