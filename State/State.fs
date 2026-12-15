namespace Tedium

open System
open System.IO

type State =
    {
        mutable Running: bool
        mutable Dirty: bool
        mutable Mode: Mode
        CommandBuffer: CommandBuffer
        SearchBuffer: TextBuffer
        mutable SearchBufferFocused: bool
        mutable TagColors: Map<string, int>
        mutable StatusLine: string
        Keymap: Keymap
    }

    static member Create(path: string) : State =
        let root = TodoListRoot.Load(path)
        let normal_mode = NormalMode.Create(root)

        normal_mode.RestorePosition(
            try
                File.ReadAllLines(path + ".pos")
            with _ ->
                [||]
        )

        {
            Running = true
            Dirty = false
            Mode = Mode.Normal(normal_mode)
            CommandBuffer = CommandBuffer()
            SearchBuffer = TextBuffer()
            SearchBufferFocused = false
            TagColors = Map.empty
            StatusLine = ""
            Keymap = Keymap()
        }

    member this.MarkDirty() : unit = this.Dirty <- true

    member this.SaveChanges() : unit =
        if this.Dirty then
            this.Mode.Root.Save()
            this.StatusLine <- sprintf "Autosaved (%s)" (DateTime.Now.ToShortTimeString())
            this.Dirty <- false

        let position =
            match this.Mode with
            | Mode.Normal nm -> nm.Position
            | Mode.Search sm -> sm.ToNormalMode().Position
            | Mode.Calendar cm -> cm.ToNormalMode().Position
            | Mode.GlobalSearch gm -> gm.ToNormalMode().Position

        File.WriteAllLines(this.Mode.Root.Path + ".pos", position)

    member this.AddKey(input: ConsoleKeyInfo) : unit =
        if this.SearchBufferFocused then
            if this.SearchBuffer.TryAddKey(input) then
                this.Mode <- this.Mode.SearchBufferChanged(this.SearchBuffer.ToString())
            else
                this.SearchBufferFocused <- false
        else
            this.CommandBuffer.AddKey(input)
