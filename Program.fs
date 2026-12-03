module TextAnalyzer.Program

open System
open System.Windows.Forms

[<EntryPoint; STAThread>]
let main _ =
    Application.EnableVisualStyles()
    Application.SetCompatibleTextRenderingDefault false
    Application.Run(MainForm.create ())
    0
