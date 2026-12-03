module TextAnalyzer.Report

open System
open TextAnalyzer.Models

let private formatDuration (minutes: float) : string =
    match minutes with
    | m when m < 1.0 -> sprintf "%d sec" (int (m * 60.0))
    | m -> sprintf "%.1f min" m

let private formatFlesch (result: AnalysisResult) : string =
    match result.FleschScore with
    | Some score -> sprintf "%.1f (%s)" score result.FleschLabel
    | None -> "N/A"

let summaryRows (result: AnalysisResult) : (string * string) list =
    [ "Words", string result.Words
      "Sentences", string result.Sentences
      "Paragraphs", string result.Paragraphs
      "Lines", string result.Lines
      "Characters (no spaces)", string result.Characters
      "Characters (with spaces)", string result.CharactersWithSpaces
      "Unique words", string result.UniqueWords
      "Lexical diversity", sprintf "%.1f%%" (result.LexicalDiversity * 100.0)
      "Avg sentence length", sprintf "%.2f words" result.AverageSentenceLength
      "Avg word length", sprintf "%.2f letters" result.AverageWordLength
      "Avg words per paragraph", sprintf "%.1f" result.WordsPerParagraph
      "Longest word", result.LongestWord
      "Longest sentence", sprintf "%d words" result.LongestSentenceWords
      "Reading time", formatDuration result.ReadingMinutes
      "Readability", result.ReadingLevel
      "Flesch score", formatFlesch result ]

let format (result: AnalysisResult) : string =
    let header = [ "Text Analysis Report"; String.replicate 46 "=" ]

    let rows =
        summaryRows result
        |> List.map (fun (name, value) -> sprintf "%-28s %s" name value)

    let frequencyHeader =
        [ ""
          "Most frequent words"
          String.replicate 46 "-"
          sprintf "%-4s %-24s %6s %8s" "#" "Word" "Count" "Share" ]

    let frequencies =
        result.TopWords
        |> List.map (fun w -> sprintf "%-4d %-24s %6d %7.2f%%" w.Rank w.Word w.Count w.Percent)

    header @ rows @ frequencyHeader @ frequencies
    |> String.concat Environment.NewLine

let toCsv (result: AnalysisResult) : string =
    let rows =
        result.TopWords
        |> List.map (fun w -> sprintf "%d,%s,%d,%.2f" w.Rank w.Word w.Count w.Percent)

    ("Rank,Word,Count,Percent" :: rows) |> String.concat Environment.NewLine
