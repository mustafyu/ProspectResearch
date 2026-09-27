using ProspectResearch.Core;

var company = new Company
{
    Name = "Test Bygg AS",
    OrgNumber = "123456789",
    EmployeeCount = 25
};

Console.WriteLine($"{company.Name} has {company.EmployeeCount} employees");
