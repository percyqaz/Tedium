open System
open System.IO
open Tedium

let config = ConfigFile.FromUserFile(".tedium")

let TODO_PATH =
    match config.Directives.TryGetValue("path") with
    | true, value -> value
    | false, _ -> Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "todo.txt")

let next (project_name: string, filter: string option) : bool =
    let root = TodoListRoot.Load(TODO_PATH)

    match root.RootElement.Items |> Seq.tryFind(fun i -> i.Name = project_name) with
    | None ->
        eprintfn "'%s' not found." project_name
        false
    | Some project ->
        match filter with
        | Some filter ->
            let query = SearchQuery.Parse(filter)

            match Seq.tryHead(query.Apply(project.Items |> Seq.where(fun i -> not i.Done))) with
            | Some item ->
                printfn "%s" item.Name
                true
            | None ->
                eprintfn "No outstanding item matching query!"
                false
        | None ->
            match Seq.tryHead(project.Items |> Seq.where(fun i -> not i.Done)) with
            | Some item ->
                printfn "%s" item.Name
                true
            | None ->
                eprintfn "No outstanding item!"
                false

[<EntryPoint>]
let main (args: string array) : int =
    match List.ofArray args with
    | [ "next"; project_name ] -> if next(project_name, None) then 0 else 1
    | [ "next"; project_name; "--filter"; filter ] -> if next(project_name, Some filter) then 0 else 1
    | "next" :: _ ->
        eprintfn "Usage: tedium next <project name> [--filter <filter>]"
        1
    | _ ->
        Tedium.loop(TODO_PATH, config.Commands)
        0
