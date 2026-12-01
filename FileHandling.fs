module TextAnalyzer.FileHandling

open System.IO
open System.Text

let loadText (path: string) : Result<string, string> =
    try
        match File.Exists path with
        | true -> Ok(File.ReadAllText(path, Encoding.UTF8))
        | false -> Error "The selected file does not exist."
    with ex ->
        Error ex.Message

let saveText (path: string) (content: string) : Result<unit, string> =
    try
        File.WriteAllText(path, content, Encoding.UTF8)
        Ok()
    with ex ->
        Error ex.Message
