namespace bar_report_backend.Data.Entities;

public abstract class Employee
{
    private Guid id;
    private string firstName = null!;
    private string lastName = null!;
    private string email = null!;
    private bool canRegisterSoftware;

    protected Employee() { }
    protected Employee(Guid id, string firstName, string lastName, string email, bool canRegisterSoftware = false)
    {
        this.id = id;
        this.firstName = firstName;
        this.lastName = lastName;
        this.email = email;
        this.canRegisterSoftware = canRegisterSoftware;
    }

    public Guid Id => id;
    public string FirstName => firstName;
    public string LastName => lastName;
    public string Email => email;
    public bool CanRegisterSoftware => canRegisterSoftware;

    public void UpdateProfile(string firstName, string lastName, string email)
    {
        this.firstName = firstName;
        this.lastName = lastName;
        this.email = email;
    }
}
