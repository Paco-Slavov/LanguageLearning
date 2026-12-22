namespace Polyglot.Domain.Enums;

public enum CefrLevel { A1 = 1, A2 = 2, B1 = 3, B2 = 4, C1 = 5, C2 = 6 }

public enum TranslationLanguage { Bulgarian = 0, English = 1 }

public enum PronounCategory
{
    Personal = 1,
    Possessive = 2,
    Reflexive = 3,
    Demonstrative = 4,
    Interrogative = 5,
    Relative = 6,
    Indefinite = 7,
    Negative = 8
}

public enum SentenceType { Positive = 1, Negative = 2, Interrogative = 3, Complex = 4, Other = 5 }

public enum ExerciseType
{
    MultipleChoice = 1,
    TranslationWriting = 2,
    ReverseTranslation = 3,
    WordMatching = 4,
    FillInBlanks = 5,
    AlphabetPractice = 6,
    GrammarExercise = 7,
    PronounExercise = 8,
    SentenceConstruction = 9
}

public enum ExerciseMode { New = 1, Mixed = 2, Review = 3 }

/// <summary>Вид учебен материал. Letter се използва само като източник на въпрос (няма прогрес за букви).</summary>
public enum StudyItemType { Word = 1, Grammar = 2, Pronoun = 3, SentenceStructure = 4, Letter = 5 }

public enum ReviewRating { Again = 1, Hard = 2, Good = 3, Easy = 4 }

public enum MasteryLevel { New = 0, Learning = 1, Familiar = 2, Known = 3, Mastered = 4 }
