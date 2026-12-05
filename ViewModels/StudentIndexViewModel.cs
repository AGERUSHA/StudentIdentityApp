// StudentIndexViewModel — студенттер тізімі беті үшін: ағымдағы беттегі жазбалар,
// іздеу мәтіні және пагинация мәліметтері.
using StudentIdentityApp.Models;

namespace StudentIdentityApp.ViewModels;

public class StudentIndexViewModel
{
    public List<Student> Students { get; set; } = new();

    // Іздеу мәтіні бет сілтемелеріне қайта беріледі, сонда келесі бетте сүзгі жоғалмайды.
    public string? SearchString { get; set; }

    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }

    // Бет саны = жазбалар саны / бір беттегі жазба саны (жоғары қарай дөңгелектеу).
    public int TotalPages => TotalCount == 0 ? 1 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    public bool HasPrevious => PageNumber > 1;
    public bool HasNext => PageNumber < TotalPages;
}
