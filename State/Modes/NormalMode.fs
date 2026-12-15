namespace Tedium

type NormalMode =
    {
        Root: TodoListRoot
        mutable Stack: (TodoElement * int) list
        mutable Scope: TodoElement
        mutable Selection: int option
    }

    member this.Items = this.Scope.Items

    member this.Selected: TodoElement option =
        match this.Selection with
        | Some index -> Some(this.Items.[index])
        | None -> None

    member this.Open() : unit =
        match this.Selection with
        | Some index ->
            this.Stack <- (this.Scope, index) :: this.Stack
            this.Scope <- this.Items.[index]
            this.Selection <- None
        | None -> ()

    member this.Close() : bool =
        match this.Stack with
        | [] -> false
        | (previous, previous_selection) :: stack ->
            this.Stack <- stack
            this.Scope <- previous
            this.Selection <- Some previous_selection
            true

    member this.InsertNewItem(new_item: TodoElement) : unit =
        let index = this.Selection |> Option.defaultValue -1
        this.Items.Insert(index + 1, new_item)
        this.Selection <- Some(index + 1)

    member this.Position: string array =
        let before =
            this.Stack |> Seq.map(fun (scope, idx) -> scope.Items.[idx].Name) |> Seq.rev |> Array.ofSeq

        match this.Selection with
        | Some index -> Array.append before [| this.Scope.Items.[index].Name |]
        | None -> before

    member this.RestorePosition(position: string array) : unit =
        while this.Close() do
            ()

        let mutable i = 0

        while i < position.Length do
            this.Selection <- this.Scope.Items |> Seq.tryFindIndex(fun x -> x.Name = position.[i])

            match this.Selection with
            | Some _ when i + 1 < position.Length ->
                this.Open()
                i <- i + 1
            | _ -> i <- position.Length

    static member Create(root: TodoListRoot) : NormalMode =
        {
            Root = root
            Stack = []
            Scope = root.RootElement
            Selection = None
        }
