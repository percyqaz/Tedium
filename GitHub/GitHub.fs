namespace Tedium

open System
open System.IO
open System.Diagnostics
open System.Text
open System.Text.Json

module GitHub =
    // load issues list from repo
    //  in this view: close, reopen, view, edit body and title, assign, create new
    // load particular issue from repo
    //  in this view: close, reopen, edit body and title, assign, back to list

    type IssueContext =
        {
            Repo: string
            Issue: string
        }

        override this.ToString() : string = sprintf "%s/#%s" this.Repo this.Issue

    type GithubContext =
        {
            Repo: string
            Issue: string option
        }

        override this.ToString() : string =
            match this.Issue with
            | Some issue -> sprintf "%s/#%s" this.Repo issue
            | None -> sprintf "%s/#???" this.Repo

    let private run_gh_command (command: string) : Result<string, string> =
        let start_info =
            ProcessStartInfo(
                "gh",
                command,
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                RedirectStandardInput = true
            )

        use proc = Process.Start(start_info)
        let read_output = proc.StandardOutput.ReadToEndAsync()
        let read_error = proc.StandardError.ReadToEndAsync()
        proc.WaitForExit()
        let output = read_output.GetAwaiter().GetResult().Trim()
        let error = read_error.GetAwaiter().GetResult().Trim()

        if proc.ExitCode <> 0 then Error(if output = "" then error else output) else Ok(output)

    let get_issues (repo: string) : Result<GithubIssue array, string> =
        $"issue list -L 100 --json assignees,author,body,labels,number,title,updatedAt --repo {repo}"
        |> run_gh_command
        |> Result.map JsonSerializer.Deserialize<GithubIssue array>

    let get_issue (ctx: IssueContext) : Result<GithubIssue, string> =
        $"issue view --json assignees,author,body,labels,number,title,updatedAt --repo {ctx.Repo} {ctx.Issue}"
        |> run_gh_command
        |> Result.map JsonSerializer.Deserialize<GithubIssue>

    let close_issue (ctx: IssueContext) : Result<unit, string> =
        $"issue close --repo {ctx.Repo} {ctx.Issue}" |> run_gh_command |> Result.map ignore

    let reopen_issue (ctx: IssueContext) : Result<unit, string> =
        $"issue reopen --repo {ctx.Repo} {ctx.Issue}" |> run_gh_command |> Result.map ignore

    let sync_with_issue (ctx: GithubContext, item: TodoElement) : Result<string, string> =

        let issue_from_item (item: TodoElement) : title: string * body: string * labels: Set<string> =
            let body = StringBuilder()
            body.AppendLine("### Overview") |> ignore

            for line in item.FrontMatter do
                body.AppendLine(line) |> ignore

            if item.Items.Count > 0 then
                body.AppendLine("").AppendLine("### Tasks") |> ignore

                for child in item.Items do
                    match child.Guts with
                    | Item i -> body.Append(if i.Done then "- [x] " else "- [ ] ").AppendLine(i.Text) |> ignore
                    | _ -> ()

            let title, labels =
                match item.Guts with
                | Item i ->
                    i.Text.Replace("\"", "'"),
                    i.Tags
                    |> Seq.choose(fun t ->
                        if t.Label.StartsWith("gh_") && t.Value.IsNone then
                            Some(t.Label.Substring(3).Replace("_", " "))
                        else
                            None
                    )
                    |> Set.ofSeq
                | File f -> f.Path, Set.empty

            title, body.ToString(), labels

        let import_github_issue (issue: GithubIssue, item: TodoElement) : Result<string, string> =
            assert (item.FrontMatter.Count = 0)

            let new_fm_lines =
                issue.Body
                    .Replace("\r", "")
                    .Replace("### Overview\n", "")
                    .Replace("\n### Tasks\n", "")
                    .TrimStart()
                    .Split("\n")

            for line in new_fm_lines do
                if line.StartsWith("- [x] ") then
                    item.Items.Add(
                        {
                            Guts = Item { Text = line.Substring(6); Done = true; Tags = Set.empty }
                            FrontMatter = ResizeArray<_>()
                            Items = ResizeArray<_>()
                        }
                    )
                elif line.StartsWith("- [ ] ") then
                    item.Items.Add(
                        {
                            Guts = Item { Text = line.Substring(6); Done = false; Tags = Set.empty }
                            FrontMatter = ResizeArray<_>()
                            Items = ResizeArray<_>()
                        }
                    )
                else
                    item.FrontMatter.Add(line)

            for label in issue.Labels do
                if String.forall (fun c -> c = ' ' || Char.IsAsciiLetter(c)) label.Name then
                    item.AddTag({ Label = "gh_" + label.Name.ToLower().Replace(" ", "_"); Value = ValueNone })

            match item.Guts with
            | Item inner -> inner.Text <- issue.Title.Replace("@", "")
            | File _ -> ()

            Ok(sprintf "Updated item with details from #%i!" issue.Number)

        let update_github_issue (existing_issue: GithubIssue, issue: string, item: TodoElement) =
            let title, body, labels = issue_from_item(item)
            let existing_labels = existing_issue.Labels |> Seq.map _.Name |> Set.ofSeq
            let preserved_labels = Set.intersect labels existing_labels

            let removed_labels =
                Set.difference existing_labels preserved_labels |> String.concat ","

            let added_labels = Set.difference labels existing_labels |> String.concat ","

            if added_labels <> "" then
                $"issue edit --add-label \"{added_labels}\" --repo {ctx.Repo} {issue}"
                |> run_gh_command
                |> function
                    | Error reason -> printfn "%s" reason
                    | _ -> ()

            if removed_labels <> "" then
                $"issue edit --remove-label \"{removed_labels}\" --repo {ctx.Repo} {issue}"
                |> run_gh_command
                |> function
                    | Error reason -> printfn "%s" reason
                    | _ -> ()

            let body_tmp = Path.GetTempFileName()
            File.WriteAllText(body_tmp, body)

            $"issue edit --title \"{title}\" --body-file {body_tmp} --repo {ctx.Repo} {issue}"
            |> run_gh_command
            |> function
                | Error reason -> Error reason
                | Ok(reply) ->
                    let issue = reply.Split("issues/").[1]
                    Ok($"Updated issue #{issue}!")

        let create_github_issue (item: TodoElement) =
            let title, body, labels = issue_from_item(item)

            let labels =
                if labels.Count > 0 then
                    let comma_sep = String.concat "," labels
                    $" --label \"{comma_sep}\""
                else
                    ""

            let body_tmp = Path.GetTempFileName()
            File.WriteAllText(body_tmp, body)

            $"issue create --title \"{title}\" --body-file {body_tmp}{labels} --repo {ctx.Repo}\""
            |> run_gh_command
            |> function
                | Error reason -> Error reason
                | Ok(reply) ->
                    let issue = reply.Split("issues/").[1]
                    item.AddTag({ Label = "gh"; Value = ValueSome issue })
                    Ok($"Created new issue #{issue}!")

        match ctx.Issue with
        | Some issue ->
            match get_issue({ Repo = ctx.Repo; Issue = issue }) with
            | Error reason -> Error reason
            | Ok existing_issue when item.FrontMatter.Count > 0 -> update_github_issue(existing_issue, issue, item)
            | Ok existing_issue -> import_github_issue(existing_issue, item)
        | None when item.FrontMatter.Count > 0 -> create_github_issue(item)
        | None -> Error("Write a description first!")

    let update_priorities (repo_root: TodoElement) : Result<string, string> =
        match repo_root.GetTagValue("repo") with
        | Some(ValueNone)
        | None -> Error("Must be in a repo!")
        | Some(ValueSome repo) ->

        match
            repo_root.Items
            |> Seq.tryPick(fun i ->
                match i.GetTagValue("gh") with
                | Some(ValueSome issue_no) when i.GetTagValue("gh_prio").IsSome -> Some(i, issue_no)
                | _ -> None
            )
        with
        | None -> Error("No item tagged @gh_prio and @gh:###!")
        | Some(prio_node, pinned_issue_no) ->
            let priorities_in_order =
                repo_root.Items
                |> Seq.choose(fun i ->
                    match i.GetTagValue("gh") with
                    | Some(ValueSome issue_no) when i.GetTagValue("gh_prio").IsNone -> Some("- #" + issue_no)
                    | _ ->
                        match i.Guts with
                        | Item item when item.Text.StartsWith("----") -> Some("#### " + item.Text)
                        | _ -> None
                )

            let body = StringBuilder()

            for line in prio_node.FrontMatter do
                body.AppendLine(line) |> ignore

            body.AppendLine("\n----") |> ignore

            for prio in priorities_in_order do
                body.AppendLine(prio) |> ignore

            let body_tmp = Path.GetTempFileName()
            File.WriteAllText(body_tmp, body.ToString())

            $"issue edit --body-file {body_tmp} --repo {repo} {pinned_issue_no}"
            |> run_gh_command
            |> function
                | Error reason -> Error reason
                | Ok(reply) ->
                    let issue = reply.Split("issues/").[1]
                    Ok($"Updated priorities issue #{issue}!")
