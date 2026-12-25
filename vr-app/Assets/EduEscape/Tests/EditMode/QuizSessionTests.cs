using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace EduEscape.Tests
{
    public class QuizSessionTests
    {
        public static QuestionDto[] Questions() => Enumerable.Range(1, 5).Select(q => new QuestionDto
        {
            questionId = q, componentId = q, contentVersion = q + 10, questionText = "Question " + q,
            options = Enumerable.Range(1, 4).Select(o => new OptionDto { optionId = q * 10 + o, text = "Option " + o }).ToArray()
        }).ToArray();

        [Test]
        public void IsCompleteOnlyAfterFiveAnswers()
        {
            var s = new QuizSession(Questions());
            for (var q = 1; q <= 5; q++)
            {
                Assert.IsFalse(s.IsComplete);
                Assert.IsTrue(s.Select(q, q * 10 + 1));
            }
            Assert.IsTrue(s.IsComplete);
        }

        [Test]
        public void SecondChoice_ReplacesTheFirst()
        {
            var s = new QuizSession(Questions());
            s.Select(1, 11);
            s.Select(1, 13);
            Assert.AreEqual(1, s.AnsweredCount);
            Assert.IsFalse(s.IsSelected(1, 11));
            Assert.IsTrue(s.IsSelected(1, 13));
        }

        [Test]
        public void UnknownIds_AreIgnored()
        {
            var s = new QuizSession(Questions());
            Assert.IsFalse(s.Select(99, 11));
            Assert.IsFalse(s.Select(1, 21));   // option of another question
            Assert.AreEqual(0, s.AnsweredCount);
        }

        [Test]
        public void Request_HasIdsAndVersions()
        {
            var s = new QuizSession(Questions());
            Assert.Throws<InvalidOperationException>(() => s.BuildRequest());
            for (var q = 1; q <= 5; q++) s.Select(q, q * 10 + 2);
            var json = JsonUtility.ToJson(s.BuildRequest());
            StringAssert.StartsWith("{\"answers\":[{\"questionId\":1,\"optionId\":12,\"contentVersion\":11}", json);
            Assert.AreEqual(5, s.BuildRequest().answers.Length);
        }

        [Test]
        public void Clear_RemovesEverySelection()
        {
            var s = new QuizSession(Questions());
            s.Select(1, 11);
            s.Clear();
            Assert.AreEqual(0, s.AnsweredCount);
        }
    }
}
