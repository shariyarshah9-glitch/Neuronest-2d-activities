using System;
using System.Collections.Generic;
using NeuroNest.Core;
using UnityEngine;

namespace NeuroNest.Gameplay
{
    /// <summary>
    /// Data representation of a single child-friendly classroom prompt.
    /// </summary>
    [Serializable]
    public class ClassroomTask
    {
        public string promptText;
        public string hintText;
        public string[] options = new string[3];
        public int correctOptionIndex;
    }

    /// <summary>
    /// Generates age-appropriate (6-10 yrs) classroom tasks with 3 large options,
    /// gentle supportive feedback on mistakes (never displays "WRONG"), and hint support.
    /// </summary>
    public class ClassroomTaskManager : MonoBehaviour
    {
        private readonly List<ClassroomTask> _tasks = new List<ClassroomTask>();
        private ActivityDifficultyConfig _config;
        private int _currentTaskIndex;
        private int _hintsRemaining;
        private int _hintsUsed;
        private int _wrongAttempts;
        private bool _hintUsedOnCurrentTask;
        private bool _wrongAttemptOnCurrentTask;

        public event Action<ClassroomTask, int, int> OnTaskPresented;
        public event Action<string, bool> OnSupportiveFeedback;
        public event Action<int> OnHintsUpdated;
        public event Action OnAllTasksCompleted;

        public int CurrentTaskIndex => _currentTaskIndex;
        public int TotalTasks => _tasks.Count;
        public int HintsUsed => _hintsUsed;
        public int HintsRemaining => _hintsRemaining;
        public int WrongAttempts => _wrongAttempts;
        public bool IsTaskSolvedOnFirstTry => !_wrongAttemptOnCurrentTask && !_hintUsedOnCurrentTask;

        private static readonly string[] GentleRetryMessages =
        {
            "Take your time! Let's look closely together.",
            "Almost there! You can do it — try another option.",
            "Good try! Take a deep breath and check again."
        };

        private static readonly string[] SupportiveSuccessMessages =
        {
            "Great focus! Well done!",
            "Awesome job! Let's check the next one!",
            "You did it! Keep going!"
        };

        public ClassroomTask CurrentTask =>
            (_currentTaskIndex >= 0 && _currentTaskIndex < _tasks.Count) ? _tasks[_currentTaskIndex] : null;

        public void InitializeTasks(ActivityDifficultyConfig config)
        {
            _config = config;
            _tasks.Clear();
            _currentTaskIndex = 0;
            _hintsUsed = 0;
            _wrongAttempts = 0;
            _hintsRemaining = config != null ? config.AvailableHints : 3;

            int count = config != null ? config.TotalTasks : 5;
            for (int i = 0; i < count; i++)
            {
                _tasks.Add(GenerateChildFriendlyTask(i));
            }

            OnHintsUpdated?.Invoke(_hintsRemaining);
        }

        public void PresentCurrentTask()
        {
            if (_currentTaskIndex >= _tasks.Count)
            {
                OnAllTasksCompleted?.Invoke();
                return;
            }

            _hintUsedOnCurrentTask = false;
            _wrongAttemptOnCurrentTask = false;
            OnTaskPresented?.Invoke(_tasks[_currentTaskIndex], _currentTaskIndex, _tasks.Count);
        }

        /// <summary>
        /// Evaluates the child's choice and returns whether the answer was correct.
        /// Never displays harsh failure labels like "WRONG".
        /// </summary>
        public bool SubmitAnswer(int optionIndex, out string selectedValue, out bool solvedFirstTry)
        {
            selectedValue = string.Empty;
            solvedFirstTry = false;

            ClassroomTask task = CurrentTask;
            if (task == null || optionIndex < 0 || optionIndex >= task.options.Length)
            {
                return false;
            }

            selectedValue = task.options[optionIndex];

            if (optionIndex == task.correctOptionIndex)
            {
                solvedFirstTry = IsTaskSolvedOnFirstTry;
                string praise = SupportiveSuccessMessages[UnityEngine.Random.Range(0, SupportiveSuccessMessages.Length)];
                OnSupportiveFeedback?.Invoke(praise, true);
                return true;
            }

            _wrongAttempts++;
            _wrongAttemptOnCurrentTask = true;
            string gentle = GentleRetryMessages[UnityEngine.Random.Range(0, GentleRetryMessages.Length)];
            OnSupportiveFeedback?.Invoke(gentle, false);
            return false;
        }

        public bool AdvanceToNextTask()
        {
            _currentTaskIndex++;
            if (_currentTaskIndex >= _tasks.Count)
            {
                OnAllTasksCompleted?.Invoke();
                return false;
            }

            PresentCurrentTask();
            return true;
        }

        public bool TryUseHint(out string hintMessage)
        {
            hintMessage = string.Empty;
            ClassroomTask task = CurrentTask;
            if (task == null || _hintsRemaining <= 0)
            {
                hintMessage = "Take your time — count carefully using the numbers on the board.";
                OnSupportiveFeedback?.Invoke(hintMessage, false);
                return false;
            }

            _hintsRemaining--;
            _hintsUsed++;
            _hintUsedOnCurrentTask = true;
            hintMessage = task.hintText;
            OnHintsUpdated?.Invoke(_hintsRemaining);
            OnSupportiveFeedback?.Invoke($"Hint: {hintMessage}", true);
            return true;
        }

        private ClassroomTask GenerateChildFriendlyTask(int index)
        {
            int maxVal = _config != null ? _config.MaxNumberRange : 10;
            bool allowSub = _config != null && _config.IncludeSubtraction;
            bool allowPattern = _config != null && _config.IncludePatterns;

            // Mix patterns cleanly on Level 3 (or when enabled) without confusing young kids
            if (allowPattern && index % 3 == 2)
            {
                int start = UnityEngine.Random.Range(1, 6);
                int step = UnityEngine.Random.Range(2, 4);
                int n1 = start;
                int n2 = start + step;
                int n3 = start + (step * 2);
                int ans = start + (step * 3);
                return BuildTask(
                    $"Find the next number:\n{n1},  {n2},  {n3},  ?",
                    $"Count up by {step} from {n3}.",
                    ans);
            }

            if (allowSub && index % 2 == 1)
            {
                int b = UnityEngine.Random.Range(1, Mathf.Max(4, maxVal / 2));
                int ans = UnityEngine.Random.Range(2, Mathf.Max(5, maxVal - b + 1));
                int a = ans + b;
                return BuildTask(
                    $"Find the correct answer:\n{a} - {b} = ?",
                    $"Start at {a} and count backward {b} steps.",
                    ans);
            }

            int x = UnityEngine.Random.Range(1, Mathf.Max(4, maxVal - 1));
            int y = UnityEngine.Random.Range(1, Mathf.Max(4, maxVal - x + 2));
            int sum = x + y;
            return BuildTask(
                $"Find the correct answer:\n{x} + {y} = ?",
                $"Start at {Mathf.Max(x, y)} and count up {Mathf.Min(x, y)} more!",
                sum);
        }

        private static ClassroomTask BuildTask(string prompt, string hint, int correctAnswer)
        {
            List<int> choices = new List<int> { correctAnswer };
            int guard = 0;
            while (choices.Count < 3 && guard < 40)
            {
                guard++;
                int offset = UnityEngine.Random.Range(-3, 4);
                int candidate = correctAnswer + offset;
                if (candidate >= 0 && !choices.Contains(candidate))
                {
                    choices.Add(candidate);
                }
            }
            while (choices.Count < 3) choices.Add(correctAnswer + choices.Count + 1);

            // Fisher-Yates shuffle
            for (int i = choices.Count - 1; i > 0; i--)
            {
                int swapIdx = UnityEngine.Random.Range(0, i + 1);
                int tmp = choices[i];
                choices[i] = choices[swapIdx];
                choices[swapIdx] = tmp;
            }

            string[] optionStrings = new string[3];
            int correctIdx = 0;
            for (int i = 0; i < 3; i++)
            {
                optionStrings[i] = choices[i].ToString();
                if (choices[i] == correctAnswer) correctIdx = i;
            }

            return new ClassroomTask
            {
                promptText = prompt,
                hintText = hint,
                options = optionStrings,
                correctOptionIndex = correctIdx
            };
        }
    }
}
