using System.Collections.Generic;

namespace PdfVariableReplacer.Services
{
    public class DummyRecord
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Designation { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public string DateOfJoining { get; set; } = string.Empty;
    }

    public class DummyDataService
    {
        public List<DummyRecord> GetDummyRecords()
        {
            return new List<DummyRecord>
            {
                new DummyRecord
                {
                    Id = "EMP001",
                    Name = "John Doe",
                    Email = "john.doe@example.com",
                    Designation = "Senior Software Engineer",
                    Department = "IT",
                    DateOfJoining = "2020-01-15"
                },
                new DummyRecord
                {
                    Id = "EMP002",
                    Name = "Jane Smith",
                    Email = "jane.smith@example.com",
                    Designation = "Product Manager",
                    Department = "Product",
                    DateOfJoining = "2019-06-20"
                },
                new DummyRecord
                {
                    Id = "EMP003",
                    Name = "Alice Johnson",
                    Email = "alice.j@example.com",
                    Designation = "UX Designer",
                    Department = "Design",
                    DateOfJoining = "2021-03-10"
                },
                new DummyRecord
                {
                    Id = "EMP004",
                    Name = "Bob Williams",
                    Email = "bob.w@example.com",
                    Designation = "DevOps Engineer",
                    Department = "Operations",
                    DateOfJoining = "2022-11-05"
                }
            };
        }
    }
}
