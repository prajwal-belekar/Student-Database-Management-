using Microsoft.Data.Sqlite;
using Newtonsoft.Json;
using StudentWebDMS.Models;
using System.Globalization;
using System.Text;

namespace StudentWebDMS.Services
{
    public class StudentService
    {
        private readonly string _dataFile;
        private readonly string _dbFile;
        private readonly string _connectionString;
        private readonly object _lock = new();

        public StudentService(IWebHostEnvironment env)
        {
            _dataFile = Path.Combine(env.ContentRootPath, "Data", "students.json");
            _dbFile = Path.Combine(env.ContentRootPath, "Data", "students.db");
            _connectionString = $"Data Source={_dbFile}";
            Directory.CreateDirectory(Path.GetDirectoryName(_dataFile)!);
            InitializeDatabase();
            SeedFromJsonIfDatabaseEmpty();
            NormalizeYearRange();
            SyncJsonFromDatabase();
        }

        // ── DB + File Sync ────────────────────────────────────────────────

        private SqliteConnection OpenConnection()
        {
            var conn = new SqliteConnection(_connectionString);
            conn.Open();
            return conn;
        }

        private void InitializeDatabase()
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                CREATE TABLE IF NOT EXISTS Students (
                    Id TEXT PRIMARY KEY,
                    Name TEXT NOT NULL,
                    Age INTEGER NOT NULL,
                    Gender TEXT NOT NULL,
                    Email TEXT NOT NULL,
                    Phone TEXT NOT NULL,
                    Course TEXT NOT NULL,
                    Year INTEGER NOT NULL CHECK (Year BETWEEN 1 AND 4),
                    GPA REAL NOT NULL,
                    Address TEXT NOT NULL,
                    EnrollmentDate TEXT NOT NULL,
                    SubjectsJson TEXT NOT NULL
                );";
            cmd.ExecuteNonQuery();

            EnsureYearCheckConstraint();
        }

        private void EnsureYearCheckConstraint()
        {
            using var conn = OpenConnection();

            using var schemaCmd = conn.CreateCommand();
            schemaCmd.CommandText = "SELECT sql FROM sqlite_master WHERE type = 'table' AND name = 'Students'";
            var tableSql = Convert.ToString(schemaCmd.ExecuteScalar()) ?? string.Empty;
            if (tableSql.Contains("CHECK (Year BETWEEN 1 AND 4)", StringComparison.OrdinalIgnoreCase))
                return;

            using var tx = conn.BeginTransaction();

            using (var createCmd = conn.CreateCommand())
            {
                createCmd.CommandText = @"
                    CREATE TABLE Students_new (
                        Id TEXT PRIMARY KEY,
                        Name TEXT NOT NULL,
                        Age INTEGER NOT NULL,
                        Gender TEXT NOT NULL,
                        Email TEXT NOT NULL,
                        Phone TEXT NOT NULL,
                        Course TEXT NOT NULL,
                        Year INTEGER NOT NULL CHECK (Year BETWEEN 1 AND 4),
                        GPA REAL NOT NULL,
                        Address TEXT NOT NULL,
                        EnrollmentDate TEXT NOT NULL,
                        SubjectsJson TEXT NOT NULL
                    );";
                createCmd.ExecuteNonQuery();
            }

            using (var copyCmd = conn.CreateCommand())
            {
                copyCmd.CommandText = @"
                    INSERT INTO Students_new (Id, Name, Age, Gender, Email, Phone, Course, Year, GPA, Address, EnrollmentDate, SubjectsJson)
                    SELECT
                        Id,
                        Name,
                        Age,
                        Gender,
                        Email,
                        Phone,
                        Course,
                        CASE
                            WHEN Year < 1 THEN 1
                            WHEN Year > 4 THEN 4
                            ELSE Year
                        END,
                        GPA,
                        Address,
                        EnrollmentDate,
                        SubjectsJson
                    FROM Students;";
                copyCmd.ExecuteNonQuery();
            }

            using (var dropCmd = conn.CreateCommand())
            {
                dropCmd.CommandText = "DROP TABLE Students;";
                dropCmd.ExecuteNonQuery();
            }

            using (var renameCmd = conn.CreateCommand())
            {
                renameCmd.CommandText = "ALTER TABLE Students_new RENAME TO Students;";
                renameCmd.ExecuteNonQuery();
            }

            tx.Commit();
        }

        private int GetStudentCount()
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM Students";
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        private void SeedFromJsonIfDatabaseEmpty()
        {
            if (GetStudentCount() > 0 || !File.Exists(_dataFile)) return;

            try
            {
                var json = File.ReadAllText(_dataFile);
                var students = JsonConvert.DeserializeObject<List<Student>>(json) ?? new List<Student>();

                using var conn = OpenConnection();
                using var tx = conn.BeginTransaction();

                foreach (var s in students)
                {
                    using var cmd = conn.CreateCommand();
                    cmd.CommandText = @"
                        INSERT OR REPLACE INTO Students
                        (Id, Name, Age, Gender, Email, Phone, Course, Year, GPA, Address, EnrollmentDate, SubjectsJson)
                        VALUES
                        (@id, @name, @age, @gender, @email, @phone, @course, @year, @gpa, @address, @enrollmentDate, @subjectsJson);";

                    cmd.Parameters.AddWithValue("@id", s.Id ?? "");
                    cmd.Parameters.AddWithValue("@name", s.Name ?? "");
                    cmd.Parameters.AddWithValue("@age", s.Age);
                    cmd.Parameters.AddWithValue("@gender", s.Gender ?? "");
                    cmd.Parameters.AddWithValue("@email", s.Email ?? "");
                    cmd.Parameters.AddWithValue("@phone", s.Phone ?? "");
                    cmd.Parameters.AddWithValue("@course", s.Course ?? "");
                    cmd.Parameters.AddWithValue("@year", s.Year);
                    cmd.Parameters.AddWithValue("@gpa", s.GPA);
                    cmd.Parameters.AddWithValue("@address", s.Address ?? "");
                    cmd.Parameters.AddWithValue("@enrollmentDate", s.EnrollmentDate.ToString("O"));
                    cmd.Parameters.AddWithValue("@subjectsJson", JsonConvert.SerializeObject(s.Subjects ?? new List<string>()));
                    cmd.ExecuteNonQuery();
                }

                tx.Commit();
            }
            catch
            {
            }
        }

        private List<Student> LoadAllFromDatabase()
        {
            var students = new List<Student>();

            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT Id, Name, Age, Gender, Email, Phone, Course, Year, GPA, Address, EnrollmentDate, SubjectsJson
                FROM Students";

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                var dateText = reader.GetString(10);
                var subjectsText = reader.GetString(11);
                var enrollmentDate = DateTime.TryParse(dateText, null, DateTimeStyles.RoundtripKind, out var parsedDate)
                    ? parsedDate
                    : DateTime.Now;
                var subjects = JsonConvert.DeserializeObject<List<string>>(subjectsText) ?? new List<string>();

                students.Add(new Student
                {
                    Id = reader.GetString(0),
                    Name = reader.GetString(1),
                    Age = reader.GetInt32(2),
                    Gender = reader.GetString(3),
                    Email = reader.GetString(4),
                    Phone = reader.GetString(5),
                    Course = reader.GetString(6),
                    Year = reader.GetInt32(7),
                    GPA = reader.GetDouble(8),
                    Address = reader.GetString(9),
                    EnrollmentDate = enrollmentDate,
                    Subjects = subjects
                });
            }

            return students;
        }

        private Student? GetByIdInternal(string id)
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT Id, Name, Age, Gender, Email, Phone, Course, Year, GPA, Address, EnrollmentDate, SubjectsJson
                FROM Students WHERE Id = @id LIMIT 1";
            cmd.Parameters.AddWithValue("@id", id);

            using var reader = cmd.ExecuteReader();
            if (!reader.Read()) return null;

            var dateText = reader.GetString(10);
            var subjectsText = reader.GetString(11);
            var enrollmentDate = DateTime.TryParse(dateText, null, DateTimeStyles.RoundtripKind, out var parsedDate)
                ? parsedDate
                : DateTime.Now;

            return new Student
            {
                Id = reader.GetString(0),
                Name = reader.GetString(1),
                Age = reader.GetInt32(2),
                Gender = reader.GetString(3),
                Email = reader.GetString(4),
                Phone = reader.GetString(5),
                Course = reader.GetString(6),
                Year = reader.GetInt32(7),
                GPA = reader.GetDouble(8),
                Address = reader.GetString(9),
                EnrollmentDate = enrollmentDate,
                Subjects = JsonConvert.DeserializeObject<List<string>>(subjectsText) ?? new List<string>()
            };
        }

        private void Upsert(Student student)
        {
            student.Year = Math.Clamp(student.Year, 1, 4);

            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO Students
                (Id, Name, Age, Gender, Email, Phone, Course, Year, GPA, Address, EnrollmentDate, SubjectsJson)
                VALUES
                (@id, @name, @age, @gender, @email, @phone, @course, @year, @gpa, @address, @enrollmentDate, @subjectsJson)
                ON CONFLICT(Id) DO UPDATE SET
                    Name = excluded.Name,
                    Age = excluded.Age,
                    Gender = excluded.Gender,
                    Email = excluded.Email,
                    Phone = excluded.Phone,
                    Course = excluded.Course,
                    Year = excluded.Year,
                    GPA = excluded.GPA,
                    Address = excluded.Address,
                    EnrollmentDate = excluded.EnrollmentDate,
                    SubjectsJson = excluded.SubjectsJson;";

            cmd.Parameters.AddWithValue("@id", student.Id);
            cmd.Parameters.AddWithValue("@name", student.Name ?? "");
            cmd.Parameters.AddWithValue("@age", student.Age);
            cmd.Parameters.AddWithValue("@gender", student.Gender ?? "");
            cmd.Parameters.AddWithValue("@email", student.Email ?? "");
            cmd.Parameters.AddWithValue("@phone", student.Phone ?? "");
            cmd.Parameters.AddWithValue("@course", student.Course ?? "");
            cmd.Parameters.AddWithValue("@year", student.Year);
            cmd.Parameters.AddWithValue("@gpa", student.GPA);
            cmd.Parameters.AddWithValue("@address", student.Address ?? "");
            cmd.Parameters.AddWithValue("@enrollmentDate", student.EnrollmentDate.ToString("O"));
            cmd.Parameters.AddWithValue("@subjectsJson", JsonConvert.SerializeObject(student.Subjects ?? new List<string>()));

            cmd.ExecuteNonQuery();
        }

        private void SyncJsonFromDatabase()
        {
            var students = LoadAllFromDatabase();
            var json = JsonConvert.SerializeObject(students, Formatting.Indented);
            File.WriteAllText(_dataFile, json);
        }

        private void NormalizeYearRange()
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE Students SET Year = 4 WHERE Year > 4";
            cmd.ExecuteNonQuery();
        }

        public byte[] ExportToCsvBytes()
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("ID,Name,Age,Gender,Email,Phone,Course,Year,GPA,Address,EnrollmentDate,Subjects");
                lock (_lock)
                {
                    foreach (var s in LoadAllFromDatabase())
                    {
                        sb.AppendLine(
                            $"{CsvEscape(s.Id)},{CsvEscape(s.Name)},{s.Age},{CsvEscape(s.Gender)},{CsvEscape(s.Email)}," +
                            $"{CsvEscape(s.Phone)},{CsvEscape(s.Course)},{s.Year},{s.GPA:F2},{CsvEscape(s.Address)}," +
                            $"{s.EnrollmentDate:yyyy-MM-dd},{CsvEscape(string.Join("; ", s.Subjects))}");
                    }
                }
                return Encoding.UTF8.GetBytes(sb.ToString());
            }
            catch { return Array.Empty<byte>(); }
        }

        private static string CsvEscape(string? value)
        {
            var text = value ?? string.Empty;
            return $"\"{text.Replace("\"", "\"\"")}\"";
        }

        // ── CRUD ──────────────────────────────────────────────────────────

        public List<Student> GetAll() { lock (_lock) return LoadAllFromDatabase(); }

        public Student? GetById(string id)
        {
            lock (_lock) return GetByIdInternal(id);
        }

        public (bool success, string message) Add(Student student)
        {
            lock (_lock)
            {
                student.Id = GenerateId();
                student.EnrollmentDate = DateTime.Now;
                Upsert(student);
                SyncJsonFromDatabase();
                return (true, $"Student {student.Name} added successfully.");
            }
        }

        public (bool success, string message) Update(Student updated)
        {
            lock (_lock)
            {
                var existing = GetByIdInternal(updated.Id);
                if (existing == null) return (false, "Student not found.");
                updated.EnrollmentDate = existing.EnrollmentDate;
                Upsert(updated);
                SyncJsonFromDatabase();
                return (true, $"Student {updated.Name} updated successfully.");
            }
        }

        public (bool success, string message) Delete(string id)
        {
            lock (_lock)
            {
                var s = GetByIdInternal(id);
                if (s == null) return (false, "Student not found.");

                using var conn = OpenConnection();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "DELETE FROM Students WHERE Id = @id";
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();

                SyncJsonFromDatabase();
                return (true, $"Student {s.Name} deleted.");
            }
        }

        // ── Search ────────────────────────────────────────────────────────

        public List<Student> Search(string? query, string? course, int? year, double? minGpa, double? maxGpa, string? sort)
        {
            lock (_lock)
            {
                IEnumerable<Student> result = LoadAllFromDatabase();

                if (!string.IsNullOrWhiteSpace(query))
                    result = result.Where(s =>
                        s.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                        s.Id.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                        s.Email.Contains(query, StringComparison.OrdinalIgnoreCase));

                if (!string.IsNullOrWhiteSpace(course))
                    result = result.Where(s => s.Course.Contains(course, StringComparison.OrdinalIgnoreCase));

                if (year.HasValue) result = result.Where(s => s.Year == year);
                if (minGpa.HasValue) result = result.Where(s => s.GPA >= minGpa);
                if (maxGpa.HasValue) result = result.Where(s => s.GPA <= maxGpa);

                result = sort switch
                {
                    "name"    => result.OrderBy(s => s.Name),
                    "gpa"     => result.OrderByDescending(s => s.GPA),
                    "course"  => result.OrderBy(s => s.Course),
                    "year"    => result.OrderBy(s => s.Year),
                    "newest"  => result.OrderByDescending(s => s.EnrollmentDate),
                    _         => result.OrderBy(s => s.Id)
                };

                return result.ToList();
            }
        }

        // ── Statistics ────────────────────────────────────────────────────

        public StudentStats GetStats()
        {
            lock (_lock)
            {
                var students = LoadAllFromDatabase();

                if (students.Count == 0) return new StudentStats();
                return new StudentStats
                {
                    TotalStudents = students.Count,
                    AverageGPA    = Math.Round(students.Average(s => s.GPA), 2),
                    HighestGPA    = students.Max(s => s.GPA),
                    LowestGPA     = students.Min(s => s.GPA),
                    AverageAge    = Math.Round(students.Average(s => s.Age), 1),
                    ByCourse      = students.GroupBy(s => s.Course).ToDictionary(g => g.Key, g => g.Count()),
                    ByYear        = students.GroupBy(s => s.Year).ToDictionary(g => g.Key, g => g.Count()),
                    ByGender      = students.GroupBy(s => s.Gender).ToDictionary(g => g.Key, g => g.Count()),
                    TopStudents   = students.OrderByDescending(s => s.GPA).Take(5).ToList()
                };
            }
        }

        // ── Helpers ───────────────────────────────────────────────────────

        public string GenerateId()
        {
            lock (_lock)
            {
                using var conn = OpenConnection();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT Id FROM Students";

                using var reader = cmd.ExecuteReader();
                int max = 1000;
                while (reader.Read())
                {
                    var id = reader.GetString(0);
                    if (id.StartsWith("STU", StringComparison.OrdinalIgnoreCase)
                        && int.TryParse(id.Replace("STU", ""), out int n)
                        && n > max)
                    {
                        max = n;
                    }
                }

                return $"STU{max + 1}";
            }
        }

        public List<string> GetAllCourses()
        {
            lock (_lock) return LoadAllFromDatabase().Select(s => s.Course).Distinct().OrderBy(c => c).ToList();
        }
    }
}
