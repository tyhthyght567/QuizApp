using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace QuizApp
{
    // Абстрактный базовый класс вопроса (Наследование и Полиморфизм)
    [JsonDerivedType(typeof(StandardQuestion), typeDiscriminator: "standard")]
    [JsonDerivedType(typeof(BonusQuestion), typeDiscriminator: "bonus")]
    public abstract class QuestionBase
    {
        public string Text { get; set; } = string.Empty;
        public List<string> Options { get; set; } = new List<string>();
        public int CorrectOptionIndex { get; set; }

        public abstract int Points { get; }
        public abstract string DifficultyLabel { get; }

        public bool CheckAnswer(int selectedIndex)
        {
            return selectedIndex == CorrectOptionIndex;
        }
    }

    // Обычный вопрос (1 балл)
    public class StandardQuestion : QuestionBase
    {
        public override int Points => 1;
        public override string DifficultyLabel => "Обычный (1 балл)";
    }

    // Сложный вопрос (2 балла)
    public class BonusQuestion : QuestionBase
    {
        public override int Points => 2;
        public override string DifficultyLabel => "Сложный (2 балла)";
    }

    // Класс викторины
    public class Quiz
    {
        public string Title { get; set; } = string.Empty;
        public List<QuestionBase> Questions { get; set; } = new List<QuestionBase>();

        public override string ToString()
        {
            return $"{Title} (Вопросов: {Questions.Count})";
        }
    }

    // Интерфейс хранилища данных (Интерфейсы)
    public interface IDataStorage<T>
    {
        void Save(string path, T data);
        T Load(string path);
    }

    // Реализация сохранения и загрузки в JSON
    public class JsonQuizStorage : IDataStorage<List<Quiz>>
    {
        private readonly JsonSerializerOptions _options = new JsonSerializerOptions
        {
            WriteIndented = true
        };

        public void Save(string path, List<Quiz> data)
        {
            string json = JsonSerializer.Serialize(data, _options);
            File.WriteAllText(path, json);
        }

        public List<Quiz> Load(string path)
        {
            if (!File.Exists(path))
                return new List<Quiz>();

            string json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<List<Quiz>>(json, _options) ?? new List<Quiz>();
        }
    }

    // Менеджер викторин с событием обновления (События и Инкапсуляция)
    public class QuizManager
    {
        private readonly List<Quiz> _quizzes;
        private readonly IDataStorage<List<Quiz>> _storage;
        private readonly string _filePath;

        public event Action? QuizzesUpdated;

        public IReadOnlyList<Quiz> Quizzes => _quizzes.AsReadOnly();

        public QuizManager(IDataStorage<List<Quiz>> storage, string filePath = "quizzes.json")
        {
            _storage = storage;
            _filePath = filePath;
            _quizzes = _storage.Load(_filePath);

            // Если файл пустой, создаём одну готовую викторину для примера
            if (_quizzes.Count == 0)
            {
                SeedDefaultQuiz();
            }
        }

        public void AddQuestionToQuiz(string quizTitle, QuestionBase question)
        {
            var quiz = _quizzes.Find(q => q.Title.Equals(quizTitle, StringComparison.OrdinalIgnoreCase));
            if (quiz == null)
            {
                quiz = new Quiz { Title = quizTitle };
                _quizzes.Add(quiz);
            }

            quiz.Questions.Add(question);
            SaveChanges();
        }

        public void DeleteQuiz(Quiz quiz)
        {
            if (_quizzes.Remove(quiz))
            {
                SaveChanges();
            }
        }

        private void SaveChanges()
        {
            _storage.Save(_filePath, _quizzes);
            QuizzesUpdated?.Invoke();
        }

        private void SeedDefaultQuiz()
        {
            var demoQuiz = new Quiz { Title = "Основы C# и ООП" };
            demoQuiz.Questions.Add(new StandardQuestion
            {
                Text = "Какое ключевое слово используется для наследования класса в C#?",
                Options = new List<string> { "extends", "inherits", ":", "implements" },
                CorrectOptionIndex = 2
            });
            demoQuiz.Questions.Add(new BonusQuestion
            {
                Text = "Какой модификатор запрещает создание экземпляров базового класса?",
                Options = new List<string> { "static", "abstract", "sealed", "virtual" },
                CorrectOptionIndex = 1
            });

            _quizzes.Add(demoQuiz);
            _storage.Save(_filePath, _quizzes);
        }
    }
}
