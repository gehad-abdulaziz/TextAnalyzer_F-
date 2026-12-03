module TextAnalyzer.MainForm

open System
open System.Drawing
open System.IO
open System.Windows.Forms
open TextAnalyzer.Models

let private accent = Color.FromArgb(37, 99, 235)
let private surface = Color.FromArgb(244, 246, 250)

let private showInfo (message: string) =
    MessageBox.Show(message, "Text Analyzer", MessageBoxButtons.OK, MessageBoxIcon.Information)
    |> ignore

let private showError (message: string) =
    MessageBox.Show(message, "Text Analyzer", MessageBoxButtons.OK, MessageBoxIcon.Error)
    |> ignore

let private createButton (text: string) (primary: bool) : Button =
    let button =
        new Button(
            Text = text,
            AutoSize = true,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            Margin = Padding(4, 4, 4, 4),
            Padding = Padding(10, 3, 10, 3)
        )

    button.FlatAppearance.BorderColor <- accent

    match primary with
    | true ->
        button.BackColor <- accent
        button.ForeColor <- Color.White
    | false ->
        button.BackColor <- Color.White
        button.ForeColor <- accent

    button

let private createToolbarLabel (text: string) : Label =
    new Label(Text = text, AutoSize = true, Margin = Padding(14, 9, 2, 0))

let private createCard (title: string) : Panel * Label =
    let caption =
        new Label(Text = title, ForeColor = Color.DimGray, AutoSize = true, Location = Point(12, 8))

    let value =
        new Label(
            Text = "-",
            Font = new Font("Segoe UI Semibold", 15.0f),
            ForeColor = accent,
            AutoSize = false,
            AutoEllipsis = true,
            Width = 176,
            Height = 34,
            Location = Point(10, 30)
        )

    let panel =
        new Panel(
            Width = 200,
            Height = 78,
            Margin = Padding(6),
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        )

    panel.Controls.Add caption
    panel.Controls.Add value
    panel, value

let private normalizeLineEndings (text: string) : string =
    text.Replace("\r\n", "\n").Replace("\n", Environment.NewLine)

let create () : Form =
    let form =
        new Form(
            Text = "Text Analyzer",
            Width = 1200,
            Height = 760,
            MinimumSize = Size(900, 560),
            StartPosition = FormStartPosition.CenterScreen,
            Font = new Font("Segoe UI", 9.5f),
            KeyPreview = true
        )

    let input =
        new TextBox(
            Multiline = true,
            AcceptsReturn = true,
            AllowDrop = true,
            ScrollBars = ScrollBars.Vertical,
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            Font = new Font("Segoe UI", 11.5f)
        )

    let inputHeader =
        new Label(
            Text = "Input text  -  type, paste, or drop a .txt file here",
            Dock = DockStyle.Top,
            Height = 28,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = Padding(10, 0, 0, 0),
            BackColor = surface,
            ForeColor = Color.DimGray
        )

    let inputHost = new Panel(Dock = DockStyle.Fill, Padding = Padding(10), BackColor = Color.White)
    inputHost.Controls.Add input
    inputHost.Controls.Add inputHeader

    let cards =
        Report.summaryRows Analysis.empty
        |> List.map (fun (name, _) -> createCard name)

    let valueLabels = cards |> List.map snd |> List.toArray

    let overview =
        new FlowLayoutPanel(Dock = DockStyle.Fill, AutoScroll = true, BackColor = surface, Padding = Padding(8))

    cards |> List.iter (fun (panel, _) -> overview.Controls.Add panel)

    let topWords =
        new DataGridView(
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            RowHeadersVisible = false,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            EnableHeadersVisualStyles = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        )

    topWords.RowTemplate.Height <- 28
    topWords.ColumnHeadersHeight <- 32
    topWords.ColumnHeadersDefaultCellStyle.BackColor <- accent
    topWords.ColumnHeadersDefaultCellStyle.ForeColor <- Color.White
    topWords.AlternatingRowsDefaultCellStyle.BackColor <- surface

    let reportBox =
        new TextBox(
            Multiline = true,
            ReadOnly = true,
            WordWrap = false,
            Dock = DockStyle.Fill,
            ScrollBars = ScrollBars.Both,
            BackColor = Color.White,
            Font = new Font("Consolas", 10.5f)
        )

    let overviewTab = new TabPage("Overview")
    let frequencyTab = new TabPage("Word frequency")
    let reportTab = new TabPage("Report")
    overviewTab.Controls.Add overview
    frequencyTab.Controls.Add topWords
    reportTab.Controls.Add reportBox

    let tabs = new TabControl(Dock = DockStyle.Fill)
    tabs.TabPages.Add overviewTab
    tabs.TabPages.Add frequencyTab
    tabs.TabPages.Add reportTab

    let split = new SplitContainer(Dock = DockStyle.Fill)
    split.Panel1.Controls.Add inputHost
    split.Panel2.Controls.Add tabs

    let openButton = createButton "Open file" false
    let analyzeButton = createButton "Analyze" true
    let clearButton = createButton "Clear" false
    let saveButton = createButton "Save report" false
    let csvButton = createButton "Export CSV" false
    let topCount = new NumericUpDown(Minimum = 1M, Maximum = 100M, Value = 10M, Width = 56, Margin = Padding(4))
    let minLength = new NumericUpDown(Minimum = 1M, Maximum = 20M, Value = 1M, Width = 50, Margin = Padding(4))
    let ignoreCommon = new CheckBox(Text = "Ignore common words", AutoSize = true, Margin = Padding(14, 8, 0, 0))
    let ignoreNumbers = new CheckBox(Text = "Ignore numbers", AutoSize = true, Margin = Padding(8, 8, 0, 0))
    let liveMode = new CheckBox(Text = "Live analysis", AutoSize = true, Margin = Padding(8, 8, 0, 0))

    let toolbar =
        new FlowLayoutPanel(Dock = DockStyle.Top, AutoSize = true, Padding = Padding(6), BackColor = surface)

    [ openButton :> Control
      analyzeButton :> Control
      clearButton :> Control
      saveButton :> Control
      csvButton :> Control
      createToolbarLabel "Top words:" :> Control
      topCount :> Control
      createToolbarLabel "Min length:" :> Control
      minLength :> Control
      ignoreCommon :> Control
      ignoreNumbers :> Control
      liveMode :> Control ]
    |> List.iter toolbar.Controls.Add

    let countsLabel = new ToolStripStatusLabel(Text = "Words: 0    Characters: 0    Lines: 0")

    let fileLabel =
        new ToolStripStatusLabel(Text = "No file loaded", Spring = true, TextAlign = ContentAlignment.MiddleRight)

    let status = new StatusStrip()
    status.Items.Add countsLabel |> ignore
    status.Items.Add fileLabel |> ignore

    form.Controls.Add split
    form.Controls.Add toolbar
    form.Controls.Add status

    let tips = new ToolTip()
    tips.SetToolTip(openButton, "Open a .txt file (Ctrl+O)")
    tips.SetToolTip(analyzeButton, "Analyze the text (F5)")
    tips.SetToolTip(saveButton, "Save the full report (Ctrl+S)")
    tips.SetToolTip(liveMode, "Re-analyze automatically while typing")
    tips.SetToolTip(minLength, "Ignore words shorter than this in the frequency list")

    let timer = new Timer(Interval = 350)
    let lastResult: AnalysisResult option ref = ref None

    let currentOptions () : Options =
        { TopN = int topCount.Value
          MinWordLength = int minLength.Value
          IgnoreCommon = ignoreCommon.Checked
          IgnoreNumbers = ignoreNumbers.Checked }

    let styleColumns () =
        match topWords.Columns.Count with
        | 0 -> ()
        | _ ->
            topWords.Columns.["Rank"].FillWeight <- 12.0f
            topWords.Columns.["Word"].FillWeight <- 38.0f
            topWords.Columns.["Count"].FillWeight <- 15.0f
            topWords.Columns.["Percent"].FillWeight <- 35.0f
            topWords.Columns.["Percent"].HeaderText <- "Share of all words"

    let showResult (result: AnalysisResult) =
        Report.summaryRows result
        |> List.iteri (fun i (_, value) -> valueLabels.[i].Text <- value)

        topWords.DataSource <- List.toArray result.TopWords
        styleColumns ()
        reportBox.Text <- Report.format result

    let clearResults () =
        valueLabels |> Array.iter (fun label -> label.Text <- "-")
        topWords.DataSource <- null
        reportBox.Clear()
        lastResult.Value <- None

    let runAnalysis () =
        let result = Analysis.analyze (currentOptions ()) input.Text
        lastResult.Value <- Some result
        showResult result

    let analyzeClicked () =
        match String.IsNullOrWhiteSpace input.Text with
        | true -> showInfo "Please type or load some text first."
        | false -> runAnalysis ()

    let refresh () =
        match String.IsNullOrWhiteSpace input.Text with
        | true -> clearResults ()
        | false -> runAnalysis ()

    let updateCounts () =
        let words = Parsing.words input.Text |> Seq.length

        countsLabel.Text <-
            sprintf "Words: %d    Characters: %d    Lines: %d" words input.TextLength input.Lines.Length

    let loadInto (path: string) =
        match FileHandling.loadText path with
        | Ok text ->
            input.Text <- normalizeLineEndings text
            fileLabel.Text <- Path.GetFileName path
            runAnalysis ()
        | Error message -> showError message

    let openFile () =
        use dialog = new OpenFileDialog(Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*")

        match dialog.ShowDialog() with
        | DialogResult.OK -> loadInto dialog.FileName
        | _ -> ()

    let withResult (action: AnalysisResult -> unit) =
        match lastResult.Value with
        | Some result -> action result
        | None -> showInfo "Run an analysis first."

    let saveWith (filter: string) (fileName: string) (content: string) =
        use dialog = new SaveFileDialog(Filter = filter, FileName = fileName)

        match dialog.ShowDialog() with
        | DialogResult.OK ->
            match FileHandling.saveText dialog.FileName content with
            | Ok() -> showInfo "File saved."
            | Error message -> showError message
        | _ -> ()

    let saveReport () =
        withResult (fun r -> saveWith "Text files (*.txt)|*.txt" "report.txt" (Report.format r))

    let exportCsv () =
        withResult (fun r -> saveWith "CSV files (*.csv)|*.csv" "word-frequency.csv" (Report.toCsv r))

    let clearAll () =
        input.Clear()
        clearResults ()
        fileLabel.Text <- "No file loaded"

    let onOptionChanged (_: EventArgs) =
        match lastResult.Value with
        | Some _ -> refresh ()
        | None -> ()

    topWords.CellPainting.Add(fun e ->
        let isShareCell =
            e.RowIndex >= 0
            && e.ColumnIndex >= 0
            && topWords.Columns.[e.ColumnIndex].Name = "Percent"

        if isShareCell then
            let percent =
                match e.Value with
                | :? float as p -> p
                | _ -> 0.0

            let maxPercent =
                match lastResult.Value with
                | Some r ->
                    match List.tryHead r.TopWords with
                    | Some w -> max w.Percent 0.0001
                    | None -> 1.0
                | None -> 1.0

            let width = int (float (e.CellBounds.Width - 8) * percent / maxPercent)
            use brush = new SolidBrush(Color.FromArgb(90, accent))
            e.PaintBackground(e.CellBounds, true)

            e.Graphics.FillRectangle(
                brush,
                Rectangle(e.CellBounds.X + 2, e.CellBounds.Y + 4, width, e.CellBounds.Height - 8)
            )

            TextRenderer.DrawText(
                e.Graphics,
                sprintf "%.2f%%" percent,
                topWords.Font,
                e.CellBounds,
                Color.Black,
                TextFormatFlags.VerticalCenter ||| TextFormatFlags.Left
            )

            e.Paint(e.ClipBounds, DataGridViewPaintParts.Border)
            e.Handled <- true)

    input.DragEnter.Add(fun e ->
        match e.Data.GetDataPresent(DataFormats.FileDrop) with
        | true -> e.Effect <- DragDropEffects.Copy
        | false -> e.Effect <- DragDropEffects.None)

    input.DragDrop.Add(fun e ->
        match e.Data.GetData(DataFormats.FileDrop) with
        | :? (string[]) as files when files.Length > 0 -> loadInto files.[0]
        | _ -> ())

    input.TextChanged.Add(fun _ ->
        timer.Stop()
        timer.Start())

    timer.Tick.Add(fun _ ->
        timer.Stop()
        updateCounts ()

        match liveMode.Checked with
        | true -> refresh ()
        | false -> ())

    openButton.Click.Add(fun _ -> openFile ())
    analyzeButton.Click.Add(fun _ -> analyzeClicked ())
    clearButton.Click.Add(fun _ -> clearAll ())
    saveButton.Click.Add(fun _ -> saveReport ())
    csvButton.Click.Add(fun _ -> exportCsv ())
    topCount.ValueChanged.Add onOptionChanged
    minLength.ValueChanged.Add onOptionChanged
    ignoreCommon.CheckedChanged.Add onOptionChanged
    ignoreNumbers.CheckedChanged.Add onOptionChanged

    form.KeyDown.Add(fun e ->
        match e.Control, e.KeyCode with
        | true, Keys.O -> openFile ()
        | true, Keys.S -> saveReport ()
        | true, Keys.A when input.Focused -> input.SelectAll()
        | _, Keys.F5 -> analyzeClicked ()
        | _ -> ())

    form.Shown.Add(fun _ -> split.SplitterDistance <- int (float form.ClientSize.Width * 0.42))

    form
