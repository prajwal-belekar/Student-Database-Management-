using System.ComponentModel.DataAnnotations;

namespace StudentWebDMS.Models
{
    public class Student
    {
        public string Id { get; set; } = "";

        [Required(ErrorMessage = "Name is required")]
        public string Name { get; set; } = "";

        [Range(15, 100, ErrorMessage = "Age must be between 15 and 100")]
        public int Age { get; set; }

        public string Gender { get; set; } = "Male";

        [EmailAddress(ErrorMessage = "Invalid email address")]
        public string Email { get; set; } = "";

        public string Phone { get; set; } = "";

        [Required(ErrorMessage = "Course is required")]
        public string Course { get; set; } = "";

        [Range(1, 6, ErrorMessage = "Year must be between 1 and 6")]
        public int Year { get; set; } = 1;

        [Range(0.0, 10.0, ErrorMessage = "GPA must be between 0.0 and 10.0")]
        public double GPA { get; set; }

        public string Address { get; set; } = "";

        public DateTime EnrollmentDate { get; set; } = DateTime.Now;

        public List<string> Subjects { get; set; } = new();

        public string GPAClass => GPA >= 8.0 ? "excellent" : GPA >= 6.5 ? "good" : "poor";
        public string GPALabel => GPA >= 8.0 ? "Excellent" : GPA >= 6.5 ? "Good" : "Needs Work";
    
    }

    public class StudentStats
    {
        public int TotalStudents { get; set; }
        public double AverageGPA { get; set; }
        public double HighestGPA { get; set; }
        public double LowestGPA { get; set; }
        public double AverageAge { get; set; }
        public Dictionary<string, int> ByCourse { get; set; } = new();
        public Dictionary<int, int> ByYear { get; set; } = new();
        public Dictionary<string, int> ByGender { get; set; } = new();
        public List<Student> TopStudents { get; set; } = new();
    }
}
