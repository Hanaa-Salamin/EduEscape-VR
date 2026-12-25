using EduEscape.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EduEscape.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db, IConfiguration config)
    {
        // ---- Admin (كلمة المرور bcrypt cost=12 حسب NFR-09، وليست نصاً عادياً) ----
        if (!await db.Admins.AnyAsync())
        {
            var username = config["Seed:AdminUsername"] ?? "admin";
            var password = config["Seed:AdminPassword"] ?? throw new InvalidOperationException("Seed:AdminPassword missing");
            db.Admins.Add(new Admin
            {
                Username = username,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password, workFactor: 12)
            });
            await db.SaveChangesAsync();
        }

        if (await db.Components.AnyAsync()) return;

        // (الاسم، الوصف، الوظيفة، نص السؤال، [4 خيارات]، فهرس الإجابة الصحيحة)
        var data = new (string Name, string Desc, string Func, string Q, string[] Opts, int Correct)[]
        {
            ("Router",
             "A networking device that forwards data packets between different networks.",
             "Connects different networks and routes packets toward their destinations.",
             "Which component connects different networks together?",
             new[] { "Router", "Switch", "NIC", "Ethernet Cable" }, 0),

            ("Switch",
             "A device that connects multiple devices inside a local area network.",
             "Forwards frames to the correct device using MAC addresses.",
             "Which component forwards frames to specific devices in a LAN using MAC addresses?",
             new[] { "Router", "Wireless Access Point", "Switch", "NIC" }, 2),

            ("Wireless Access Point",
             "A device that allows wireless devices to join a wired network using Wi-Fi.",
             "Provides wireless connectivity to a wired local network.",
             "Which component provides Wi-Fi connectivity to a wired network?",
             new[] { "Ethernet Cable", "Switch", "NIC", "Wireless Access Point" }, 3),

            ("Network Interface Card",
             "A hardware component that lets a computer connect to a network.",
             "Provides the physical interface and MAC address for network communication.",
             "Which component allows a computer to connect to a network?",
             new[] { "Router", "NIC", "Switch", "Ethernet Cable" }, 1),

            ("Ethernet Cable",
             "A physical cable that carries data signals between wired network devices.",
             "Transmits data between devices such as computers, switches, and routers.",
             "Which component physically carries data between wired devices?",
             new[] { "Wireless Access Point", "NIC", "Router", "Ethernet Cable" }, 3),
        };

        foreach (var d in data)
        {
            var component = new Component { Name = d.Name, Description = d.Desc, Function = d.Func };
            var question = new Question
            {
                Component = component,
                QuestionText = d.Q,
                ContentVersion = 1,
                Options = d.Opts.Select((text, i) => new Option { OptionText = text, IsCorrect = i == d.Correct }).ToList()
            };
            db.Questions.Add(question);   // يضيف Component + Options تلقائياً
        }
        await db.SaveChangesAsync();
    }
}
