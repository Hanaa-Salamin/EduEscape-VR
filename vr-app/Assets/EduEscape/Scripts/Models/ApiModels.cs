using System;

namespace EduEscape
{
    // Field names match the JSON of the ASP.NET Core API (see docs, tables 3.8 - 3.10 of the SRS).

    [Serializable] public class ComponentDto { public int componentId; public string name; public string description; public string function; }

    [Serializable] public class OptionDto { public int optionId; public string text; }

    [Serializable] public class QuestionDto
    {
        public int questionId;
        public int componentId;
        public int contentVersion;
        public string questionText;
        public OptionDto[] options;
    }

    [Serializable] public class AnswerDto { public int questionId; public int optionId; public int contentVersion; }

    [Serializable] public class EvaluateRequest { public AnswerDto[] answers; }

    [Serializable] public class EvaluateResponse { public int score; public int totalQuestions; public bool passed; }

    [Serializable] public class ErrorResponse { public ErrorBody error; }

    [Serializable] public class ErrorBody { public string code; public string message; }
}
