module TextAnalyzer.Parsing

open System
open System.Text
open System.Text.RegularExpressions

let private isWordChar (c: char) : bool =
    match c with
    | '\'' -> true
    | _ -> Char.IsLetterOrDigit c

let private isSentenceEnd (text: string) (i: int) : bool =
    match text.[i] with
    | '.' -> i = text.Length - 1 || Char.IsWhiteSpace(text.[i + 1])
    | '!' | '?' | '\u061F' | '\u2026' -> true
    | _ -> false

let words (text: string) : string seq =
    seq {
        let buffer = StringBuilder()

        for c in text do
            match isWordChar c with
            | true -> buffer.Append(c) |> ignore
            | false ->
                if buffer.Length > 0 then
                    yield buffer.ToString()
                    buffer.Clear() |> ignore

        if buffer.Length > 0 then
            yield buffer.ToString()
    }
    |> Seq.map (fun w -> w.Trim('\''))
    |> Seq.filter (fun w -> w.Length > 0)

let sentences (text: string) : string seq =
    seq {
        let buffer = StringBuilder()

        for i in 0 .. text.Length - 1 do
            match isSentenceEnd text i with
            | true ->
                yield buffer.ToString()
                buffer.Clear() |> ignore
            | false -> buffer.Append(text.[i]) |> ignore

        yield buffer.ToString()
    }
    |> Seq.map (fun s -> s.Trim())
    |> Seq.filter (fun s -> Seq.exists (fun c -> Char.IsLetterOrDigit c) s)

let paragraphs (text: string) : string seq =
    Regex.Split(text, @"(?:\r?\n[ \t]*){2,}")
    |> Seq.map (fun p -> p.Trim())
    |> Seq.filter (fun p -> p.Length > 0)
