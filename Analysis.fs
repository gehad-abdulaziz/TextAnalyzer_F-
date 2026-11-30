module TextAnalyzer.Analysis

open System
open TextAnalyzer.Models

let private commonWords =
    set [ "the"; "a"; "an"; "and"; "or"; "but"; "of"; "to"; "in"; "on"; "at"; "by"; "for"
          "with"; "from"; "is"; "are"; "was"; "were"; "be"; "been"; "it"; "this"; "that"
          "these"; "those"; "as"; "not"; "i"; "you"; "he"; "she"; "we"; "they"; "his"; "her"
          "its"; "our"; "their"; "في"; "من"; "على"; "إلى"; "عن"; "و"; "أن"; "هذا"; "هذه"
          "ذلك"; "التي"; "الذي"; "مع"; "كان" ]

let private wordsPerMinute = 200.0

let private safeDivide (total: int) (count: int) : float =
    match count with
    | 0 -> 0.0
    | _ -> float total / float count

let private classify (averageSentenceLength: float) : string =
    match averageSentenceLength with
    | a when a = 0.0 -> "N/A"
    | a when a <= 10.0 -> "Very easy"
    | a when a <= 15.0 -> "Easy"
    | a when a <= 20.0 -> "Moderate"
    | a when a <= 25.0 -> "Hard"
    | _ -> "Very hard"

let private fleschLabel (score: float) : string =
    match score with
    | s when s >= 90.0 -> "Very easy"
    | s when s >= 80.0 -> "Easy"
    | s when s >= 70.0 -> "Fairly easy"
    | s when s >= 60.0 -> "Standard"
    | s when s >= 50.0 -> "Fairly difficult"
    | s when s >= 30.0 -> "Difficult"
    | _ -> "Very difficult"

let private isNumber (word: string) : bool =
    word |> Seq.forall (fun c -> Char.IsDigit c)

let private keep (options: Options) (word: string) : bool =
    word.Length >= options.MinWordLength
    && not (options.IgnoreNumbers && isNumber word)
    && not (options.IgnoreCommon && commonWords.Contains word)

let private isVowel (c: char) : bool = "aeiouy".IndexOf(c) >= 0

let private countVowelGroups (state: int * bool) (c: char) : int * bool =
    let count, previousVowel = state
    let vowel = isVowel c

    match vowel, previousVowel with
    | true, false -> count + 1, true
    | _ -> count, vowel

let private syllables (word: string) : int =
    let lower = word.ToLowerInvariant()
    let groups = lower |> Seq.fold countVowelGroups (0, false) |> fst

    let silentE =
        lower.Length > 2
        && lower.EndsWith("e")
        && not (lower.EndsWith("le"))
        && groups > 1

    max 1 (if silentE then groups - 1 else groups)

let private isMostlyLatin (text: string) : bool =
    let letters = text |> Seq.filter (fun c -> Char.IsLetter c) |> Seq.length
    let latin = text |> Seq.filter (fun c -> Char.IsLetter c && c < '\u0250') |> Seq.length
    letters > 0 && latin * 10 >= letters * 7

let private fleschScore (text: string) (words: string list) (sentenceCount: int) : float option =
    match words, sentenceCount with
    | [], _
    | _, 0 -> None
    | _ when not (isMostlyLatin text) -> None
    | _ ->
        let wordCount = List.length words
        let totalSyllables = words |> List.sumBy syllables

        let score =
            206.835
            - 1.015 * safeDivide wordCount sentenceCount
            - 84.6 * safeDivide totalSyllables wordCount

        Some(max 0.0 (min 100.0 score))

let wordFrequency (options: Options) (totalWords: int) (words: string seq) : WordCount list =
    words
    |> Seq.map (fun w -> w.ToLowerInvariant())
    |> Seq.filter (keep options)
    |> Seq.countBy id
    |> Seq.sortBy (fun (w, c) -> -c, w)
    |> Seq.truncate options.TopN
    |> Seq.mapi (fun i (w, c) ->
        { Rank = i + 1
          Word = w
          Count = c
          Percent = 100.0 * safeDivide c totalWords })
    |> Seq.toList

let empty: AnalysisResult =
    { Words = 0
      Sentences = 0
      Paragraphs = 0
      Lines = 0
      Characters = 0
      CharactersWithSpaces = 0
      UniqueWords = 0
      LexicalDiversity = 0.0
      AverageSentenceLength = 0.0
      AverageWordLength = 0.0
      WordsPerParagraph = 0.0
      LongestWord = ""
      LongestSentenceWords = 0
      ReadingMinutes = 0.0
      ReadingLevel = "N/A"
      FleschScore = None
      FleschLabel = "N/A"
      TopWords = [] }

let analyze (options: Options) (text: string) : AnalysisResult =
    let wordList = Parsing.words text |> Seq.toList
    let sentenceList = Parsing.sentences text |> Seq.toList
    let wordCount = List.length wordList
    let sentenceCount = List.length sentenceList
    let paragraphCount = Parsing.paragraphs text |> Seq.length

    let lineCount =
        text.Split('\n')
        |> Array.filter (fun l -> not (String.IsNullOrWhiteSpace l))
        |> Array.length

    let charactersNoSpaces =
        text |> Seq.filter (fun c -> not (Char.IsWhiteSpace c)) |> Seq.length

    let uniqueWords =
        wordList
        |> List.map (fun w -> w.ToLowerInvariant())
        |> List.distinct
        |> List.length

    let averageSentence = safeDivide wordCount sentenceCount
    let totalLetters = wordList |> List.sumBy (fun w -> w.Length)

    let longestSentence =
        sentenceList
        |> List.fold (fun best s -> max best (Parsing.words s |> Seq.length)) 0

    let longestWord =
        wordList
        |> List.fold (fun (best: string) (w: string) -> if w.Length > best.Length then w else best) ""

    let flesch = fleschScore text wordList sentenceCount

    let fleschText =
        match flesch with
        | Some score -> fleschLabel score
        | None -> "N/A"

    { Words = wordCount
      Sentences = sentenceCount
      Paragraphs = paragraphCount
      Lines = lineCount
      Characters = charactersNoSpaces
      CharactersWithSpaces = text.Length
      UniqueWords = uniqueWords
      LexicalDiversity = safeDivide uniqueWords wordCount
      AverageSentenceLength = averageSentence
      AverageWordLength = safeDivide totalLetters wordCount
      WordsPerParagraph = safeDivide wordCount paragraphCount
      LongestWord = longestWord
      LongestSentenceWords = longestSentence
      ReadingMinutes = float wordCount / wordsPerMinute
      ReadingLevel = classify averageSentence
      FleschScore = flesch
      FleschLabel = fleschText
      TopWords = wordFrequency options wordCount wordList }
