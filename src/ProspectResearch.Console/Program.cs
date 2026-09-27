using ProspectResearch.Core;

// Ask Brønnøysund for a company by name.
var brreg = new BrregClient();
var company = await brreg.SearchByNameAsync("veidekke");

// Print what we found, or a message if nothing matched.
if (company == null)
{
    Console.WriteLine("No company found.");
}
else
{
    Console.WriteLine($"Name:          {company.Name}");
    Console.WriteLine($"Org number:    {company.OrgNumber}");
    Console.WriteLine($"Employees:     {company.EmployeeCount}");
    Console.WriteLine($"Industry code: {company.IndustryCode}");
    Console.WriteLine($"Address:       {company.Address}");
    Console.WriteLine($"Municipality:  {company.Municipality}");
}
