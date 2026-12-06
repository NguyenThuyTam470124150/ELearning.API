using ELearning.API.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace ELearning.API.Data;

public static class DbSeeder
{
    private const string Video1 = "https://commondatastorage.googleapis.com/gtv-videos-bucket/sample/BigBuckBunny.mp4";
    private const string Video2 = "https://commondatastorage.googleapis.com/gtv-videos-bucket/sample/ElephantsDream.mp4";
    private const string SamplePdf = "https://www.w3.org/WAI/ER/tests/xhtml/testfiles/resources/pdf/dummy.pdf";

    private static async Task<(List<Section> Sections, List<Lesson> Lessons)> AddCurriculumAsync(
        ApplicationDbContext context,
        int courseId,
        params (string SectionTitle, string[] LessonTitles)[] curriculum)
    {
        var sections = new List<Section>();
        var allLessons = new List<Lesson>();

        for (int sIdx = 0; sIdx < curriculum.Length; sIdx++)
        {
            var sec = new Section
            {
                CourseId = courseId,
                Title = curriculum[sIdx].SectionTitle,
                OrderIndex = sIdx + 1
            };
            context.Sections.Add(sec);
            sections.Add(sec);
        }
        await context.SaveChangesAsync();

        for (int sIdx = 0; sIdx < curriculum.Length; sIdx++)
        {
            var sec = sections[sIdx];
            var titles = curriculum[sIdx].LessonTitles;
            for (int lIdx = 0; lIdx < titles.Length; lIdx++)
            {
                var lesson = new Lesson
                {
                    SectionId = sec.Id,
                    Title = titles[lIdx],
                    VideoUrl = (sIdx + lIdx) % 2 == 0 ? Video1 : Video2,
                    DocumentUrl = lIdx == 0 ? SamplePdf : null,
                    DocumentName = lIdx == 0 ? $"TaiLieu_Chuong{sIdx + 1}_Bai{lIdx + 1}.pdf" : null,
                    DurationSeconds = 480 + ((sIdx * 3 + lIdx) % 7) * 95,
                    IsPreview = sIdx == 0 && lIdx == 0,
                    OrderIndex = lIdx + 1
                };
                context.Lessons.Add(lesson);
                allLessons.Add(lesson);
            }
        }
        await context.SaveChangesAsync();

        return (sections, allLessons);
    }

    public static async Task SeedAsync(ApplicationDbContext context)
    {
        await context.Database.EnsureCreatedAsync();

        if (await context.Users.AnyAsync())
            return;

        // 1. Users (Mật khẩu chung cho demo: "123456")
        var defaultHash = BCrypt.Net.BCrypt.HashPassword("123456");

        var admin = new User
        {
            FullName = "Quản trị viên Hệ thống",
            Email = "admin@elearning.vn",
            PasswordHash = defaultHash,
            Role = "Admin",
            Bio = "Quản trị hệ thống LMS E-Learning",
            AvatarUrl = "https://ui-avatars.com/api/?name=Admin+LMS&background=1e3a8a&color=fff"
        };

        var instructor1 = new User
        {
            FullName = "ThS. Trần Minh Đức",
            Email = "instructor@elearning.vn",
            PasswordHash = defaultHash,
            Role = "Instructor",
            InstructorRequestStatus = "Approved",
            Bio = "Chuyên gia ASP.NET Core, SQL Server & Kiến trúc Microservices với 8 năm kinh nghiệm.",
            AvatarUrl = "https://ui-avatars.com/api/?name=Tran+Minh+Duc&background=047857&color=fff"
        };

        var instructor2 = new User
        {
            FullName = "Kỹ sư Lê Hoàng Nam",
            Email = "nam.le@elearning.vn",
            PasswordHash = defaultHash,
            Role = "Instructor",
            InstructorRequestStatus = "Approved",
            Bio = "Senior Frontend & DevOps Engineer chuyên ReactJS, TypeScript & Docker.",
            AvatarUrl = "https://ui-avatars.com/api/?name=Le+Hoang+Nam&background=0369a1&color=fff"
        };

        var instructor3 = new User
        {
            FullName = "TS. Nguyễn Thu Thảo",
            Email = "thao.nguyen@elearning.vn",
            PasswordHash = defaultHash,
            Role = "Instructor",
            InstructorRequestStatus = "Approved",
            Bio = "Giảng viên Thuật toán, C++/Java/Python, Trí tuệ nhân tạo & Flutter.",
            AvatarUrl = "https://ui-avatars.com/api/?name=Nguyen+Thu+Thao&background=7c3aed&color=fff"
        };

        var student1 = new User
        {
            FullName = "Nguyễn Văn An",
            Email = "student@elearning.vn",
            PasswordHash = defaultHash,
            Role = "Student",
            Bio = "Sinh viên năm cuối ngành Công nghệ Phần mềm",
            AvatarUrl = "https://ui-avatars.com/api/?name=Nguyen+Van+An&background=4f46e5&color=fff"
        };

        var student2 = new User
        {
            FullName = "Phạm Thị Lan",
            Email = "lan.pham@elearning.vn",
            PasswordHash = defaultHash,
            Role = "Student",
            InstructorRequestStatus = "Pending",
            Bio = "Lập trình viên SQL Server mong muốn đăng ký làm giảng viên chia sẻ kiến thức.",
            AvatarUrl = "https://ui-avatars.com/api/?name=Pham+Thi+Lan&background=be185d&color=fff"
        };

        var student3 = new User
        {
            FullName = "Trần Quốc Huy",
            Email = "huy.tran@elearning.vn",
            PasswordHash = defaultHash,
            Role = "Student",
            Bio = "Kỹ sư phần mềm đang nâng cao kỹ năng Cloud, Thuật toán & Mobile.",
            AvatarUrl = "https://ui-avatars.com/api/?name=Tran+Quoc+Huy&background=0f766e&color=fff"
        };

        context.Users.AddRange(admin, instructor1, instructor2, instructor3, student1, student2, student3);
        await context.SaveChangesAsync();

        // 2. Categories (7 danh mục)
        var catAlgo = new Category { Name = "Thuật toán & Ngôn ngữ lõi", Slug = "thuat-toan-ngon-ngu-loi", Description = "C++, Java, OOP và Cấu trúc dữ liệu & Giải thuật chuẩn CodeLearn." };
        var catBackend = new Category { Name = "Lập trình Backend", Slug = "lap-trinh-backend", Description = "ASP.NET Core, RESTful API và Bảo mật ứng dụng Web." };
        var catFrontend = new Category { Name = "Lập trình Frontend", Slug = "lap-trinh-frontend", Description = "ReactJS, TypeScript, Redux Toolkit và Tailwind CSS." };
        var catDatabase = new Category { Name = "Cơ sở dữ liệu", Slug = "co-so-du-lieu", Description = "SQL cơ bản đến nâng cao, SQL Server, PostgreSQL & tối ưu truy vấn." };
        var catCloud = new Category { Name = "DevOps & Cloud", Slug = "devops-cloud", Description = "Docker, Kubernetes, CI/CD và triển khai hệ thống." };
        var catAI = new Category { Name = "Trí tuệ nhân tạo & Python", Slug = "tri-tue-nhan-tao-python", Description = "Python, Machine Learning, Deep Learning và LLM." };
        var catMobile = new Category { Name = "Phát triển Mobile", Slug = "phat-trien-mobile", Description = "Flutter, React Native cho iOS và Android." };

        context.Categories.AddRange(catAlgo, catBackend, catFrontend, catDatabase, catCloud, catAI, catMobile);
        await context.SaveChangesAsync();

        // 3. Courses (12 khóa Published + 2 khóa Pending chờ duyệt)
        var c1 = new Course
        {
            Title = "Lập trình Fullstack ASP.NET Core & ReactJS Thực Chiến",
            Slug = "lap-trinh-fullstack-aspnet-core-reactjs",
            Description = "Lộ trình dài hơi 14 bài học xây dựng hoàn chỉnh hệ thống LMS chuẩn RESTful API với ASP.NET Core, EF Core, JWT Refresh Token Rotation, VNPay và ReactJS 18.",
            ThumbnailUrl = "https://images.unsplash.com/photo-1555066931-4365d14bab8c?auto=format&fit=crop&w=900&q=80",
            Price = 0,
            Status = "Published",
            CategoryId = catBackend.Id,
            InstructorId = instructor1.Id,
            CreatedAt = DateTime.UtcNow.AddDays(-40)
        };

        var c2 = new Course
        {
            Title = "Cấu Trúc Dữ Liệu và Giải Thuật (Chuẩn Lộ Trình CodeLearn)",
            Slug = "cau-truc-du-lieu-va-giai-thuat-codelearn",
            Description = "Khóa học nền tảng 16 bài giảng chuyên sâu về Array, Linked List, Stack, Queue, Tree, Graph, Tìm kiếm, Sắp xếp, Tham lam và Quy hoạch động (Dynamic Programming) phục vụ phỏng vấn Big Tech.",
            ThumbnailUrl = "https://images.unsplash.com/photo-1509228468518-180dd4864904?auto=format&fit=crop&w=900&q=80",
            Price = 0,
            Status = "Published",
            CategoryId = catAlgo.Id,
            InstructorId = instructor3.Id,
            CreatedAt = DateTime.UtcNow.AddDays(-36)
        };

        var c3 = new Course
        {
            Title = "Lập Trình C++ Từ Cơ Bản Đến Thư Viện Chuẩn STL",
            Slug = "lap-trinh-cpp-co-ban-den-stl",
            Description = "Tham khảo lộ trình thực hành CodeLearn: từ cú pháp, con trỏ, quản lý bộ nhớ, OOP C++ cho đến làm chủ toàn bộ container và thuật toán trong thư viện chuẩn STL.",
            ThumbnailUrl = "https://images.unsplash.com/photo-1542831371-29b0f74f9713?auto=format&fit=crop&w=900&q=80",
            Price = 299000,
            DiscountPrice = 199000,
            Status = "Published",
            CategoryId = catAlgo.Id,
            InstructorId = instructor3.Id,
            CreatedAt = DateTime.UtcNow.AddDays(-34)
        };

        var c4 = new Course
        {
            Title = "Lập Trình Java & Hướng Đối Tượng (Java OOP) Chuyên Sâu",
            Slug = "lap-trinh-java-oop-chuyen-sau",
            Description = "Làm chủ ngôn ngữ Java từ nền tảng, 4 tính chất OOP, Collections Framework, Generics, Exception Handling, Java Streams API đến kết nối CSDL JDBC.",
            ThumbnailUrl = "https://images.unsplash.com/photo-1517694712202-14dd9538aa97?auto=format&fit=crop&w=900&q=80",
            Price = 499000,
            DiscountPrice = 349000,
            Status = "Published",
            CategoryId = catAlgo.Id,
            InstructorId = instructor1.Id,
            CreatedAt = DateTime.UtcNow.AddDays(-31)
        };

        var c5 = new Course
        {
            Title = "ReactJS 18 & Redux Toolkit Từ Cơ Bản Đến Nâng Cao",
            Slug = "reactjs-18-redux-toolkit-nang-cao",
            Description = "Lộ trình 12 bài thực chiến làm chủ Component Architecture, Custom Hooks, Redux Toolkit, Axios Interceptors, React Router v6 và tối ưu hiệu năng ứng dụng SPA.",
            ThumbnailUrl = "https://images.unsplash.com/photo-1633356122544-f134324a6cee?auto=format&fit=crop&w=900&q=80",
            Price = 599000,
            DiscountPrice = 399000,
            Status = "Published",
            CategoryId = catFrontend.Id,
            InstructorId = instructor2.Id,
            CreatedAt = DateTime.UtcNow.AddDays(-28)
        };

        var c6 = new Course
        {
            Title = "SQL Thực Chiến Từ Cơ Bản Đến Nâng Cao (SQL Server & PostgreSQL)",
            Slug = "sql-thuc-chien-co-ban-den-nang-cao",
            Description = "Thành thạo truy vấn SQL từ SELECT/GROUP BY, JOIN nhiều bảng, Subquery, CTE, Window Functions cho tới thiết kế chuẩn hóa 3NF và tối ưu Execution Plan.",
            ThumbnailUrl = "https://images.unsplash.com/photo-1544383835-bda2bc66a55d?auto=format&fit=crop&w=900&q=80",
            Price = 450000,
            Status = "Published",
            CategoryId = catDatabase.Id,
            InstructorId = instructor1.Id,
            CreatedAt = DateTime.UtcNow.AddDays(-24)
        };

        var c7 = new Course
        {
            Title = "Python & Machine Learning Thực Chiến Từ Zero",
            Slug = "python-machine-learning-thuc-chien",
            Description = "Lộ trình 10 bài học từ Python cơ bản, NumPy, Pandas, trực quan hóa dữ liệu đến huấn luyện và đánh giá mô hình Machine Learning với Scikit-Learn.",
            ThumbnailUrl = "https://images.unsplash.com/photo-1526374965328-7f61d4dc18c5?auto=format&fit=crop&w=900&q=80",
            Price = 0,
            Status = "Published",
            CategoryId = catAI.Id,
            InstructorId = instructor3.Id,
            CreatedAt = DateTime.UtcNow.AddDays(-20)
        };

        var c8 = new Course
        {
            Title = "Docker, Kubernetes & CI/CD Cho Lập Trình Viên Web",
            Slug = "docker-kubernetes-cicd-thuc-chien",
            Description = "Đóng gói ứng dụng ASP.NET Core & ReactJS bằng Multi-stage Dockerfile, Docker Compose, GitHub Actions CI/CD và triển khai lên Kubernetes.",
            ThumbnailUrl = "https://images.unsplash.com/photo-1667372393119-3d4c48d07fc9?auto=format&fit=crop&w=900&q=80",
            Price = 699000,
            DiscountPrice = 499000,
            Status = "Published",
            CategoryId = catCloud.Id,
            InstructorId = instructor2.Id,
            CreatedAt = DateTime.UtcNow.AddDays(-17)
        };

        var c9 = new Course
        {
            Title = "Xây Dựng Ứng Dụng Di Động Đa Nền Tảng Với Flutter",
            Slug = "xay-dung-ung-dung-di-dong-flutter",
            Description = "Lập trình Dart, Widget Tree, Material 3, State Management với Riverpod và tích hợp RESTful API xuất bản lên iOS & Android.",
            ThumbnailUrl = "https://images.unsplash.com/photo-1512941937669-90a1b58e7e9c?auto=format&fit=crop&w=900&q=80",
            Price = 750000,
            DiscountPrice = 549000,
            Status = "Published",
            CategoryId = catMobile.Id,
            InstructorId = instructor3.Id,
            CreatedAt = DateTime.UtcNow.AddDays(-14)
        };

        var c10 = new Course
        {
            Title = "TypeScript Chuyên Sâu & Clean Architecture Frontend",
            Slug = "typescript-chuyen-sau-clean-architecture",
            Description = "Áp dụng Generics, Utility Types, Zod Validation và tổ chức kiến trúc dự án React + TypeScript quy mô doanh nghiệp.",
            ThumbnailUrl = "https://images.unsplash.com/photo-1516116216624-53e697fedbea?auto=format&fit=crop&w=900&q=80",
            Price = 350000,
            Status = "Published",
            CategoryId = catFrontend.Id,
            InstructorId = instructor2.Id,
            CreatedAt = DateTime.UtcNow.AddDays(-10)
        };

        var c11 = new Course
        {
            Title = "Bảo Mật Ứng Dụng Web (OWASP Top 10, JWT & OAuth2)",
            Slug = "bao-mat-ung-dung-web-owasp-jwt",
            Description = "Phòng chống SQL Injection, XSS, CSRF, Mass Assignment và thiết kế hệ thống xác thực JWT + Refresh Token Rotation chuẩn an toàn.",
            ThumbnailUrl = "https://images.unsplash.com/photo-1550751827-4bd374c3f58b?auto=format&fit=crop&w=900&q=80",
            Price = 0,
            Status = "Published",
            CategoryId = catBackend.Id,
            InstructorId = instructor1.Id,
            CreatedAt = DateTime.UtcNow.AddDays(-7)
        };

        var c12 = new Course
        {
            Title = "Git, GitHub & Quy Trình Làm Việc Nhóm Agile/Scrum",
            Slug = "git-github-agile-scrum-thuc-chien",
            Description = "Làm chủ Git Branching, Rebase, Cherry-pick, xử lý Merge Conflict, Code Review trên Pull Request và quy trình phát triển phần mềm chuyên nghiệp.",
            ThumbnailUrl = "https://images.unsplash.com/photo-1556075798-4825dfaaf498?auto=format&fit=crop&w=900&q=80",
            Price = 0,
            Status = "Published",
            CategoryId = catCloud.Id,
            InstructorId = instructor2.Id,
            CreatedAt = DateTime.UtcNow.AddDays(-4)
        };

        var c13Pending = new Course
        {
            Title = "ASP.NET Core Microservices & RabbitMQ",
            Slug = "aspnet-core-microservices-rabbitmq",
            Description = "Kiến trúc Microservices thực chiến với YARP API Gateway, Event-Driven Messaging qua RabbitMQ và Distributed Caching Redis.",
            ThumbnailUrl = "https://images.unsplash.com/photo-1451187580459-43490279c0fa?auto=format&fit=crop&w=900&q=80",
            Price = 799000,
            Status = "Pending",
            CategoryId = catCloud.Id,
            InstructorId = instructor1.Id,
            CreatedAt = DateTime.UtcNow.AddDays(-2)
        };

        var c14Pending = new Course
        {
            Title = "Xây Dựng Trợ Lý AI Chatbot Với LangChain & RAG",
            Slug = "xay-dung-tro-ly-ai-langchain-rag",
            Description = "Tích hợp LLM, Vector Database và kỹ thuật Retrieval-Augmented Generation để xây dựng trợ lý hỏi đáp tài liệu doanh nghiệp.",
            ThumbnailUrl = "https://images.unsplash.com/photo-1677442136019-21780ecad995?auto=format&fit=crop&w=900&q=80",
            Price = 899000,
            Status = "Pending",
            CategoryId = catAI.Id,
            InstructorId = instructor3.Id,
            CreatedAt = DateTime.UtcNow.AddDays(-1)
        };

        context.Courses.AddRange(c1, c2, c3, c4, c5, c6, c7, c8, c9, c10, c11, c12, c13Pending, c14Pending);
        await context.SaveChangesAsync();

        // 4. Tạo giáo trình dài, bài bản cho từng khóa học (8 -> 16 bài/khóa)
        var cur1 = await AddCurriculumAsync(context, c1.Id,
            ("Chương 1: Khởi tạo dự án & Kiến trúc 3-Layer ASP.NET Core", new[] {
                "Bài 1: Tổng quan kiến trúc Client-Server & RESTful API",
                "Bài 2: Tổ chức thư mục chuẩn Controllers - Services - Data",
                "Bài 3: Dependency Injection (DI) & Middleware Pipeline",
                "Bài 4: Xử lý ngoại lệ toàn cục với Global Exception Middleware"
            }),
            ("Chương 2: Entity Framework Core & Thiết kế CSDL 3NF", new[] {
                "Bài 5: Mô hình hóa 14 thực thể LMS chuẩn hóa 3NF",
                "Bài 6: Cấu hình Fluent API, Unique Index & DeleteBehavior",
                "Bài 7: Code-First Migrations & Tự động nạp Seed Data"
            }),
            ("Chương 3: Bảo mật JWT, Refresh Token & Phân quyền RBAC", new[] {
                "Bài 8: Băm mật khẩu an toàn với BCrypt & Đăng ký tài khoản",
                "Bài 9: Xây dựng JWT Bearer Authentication & Claims",
                "Bài 10: Cơ chế Refresh Token Rotation chống đánh cắp phiên",
                "Bài 11: DTO Validation chống Mass Assignment & Resource Ownership"
            }),
            ("Chương 4: Tích hợp VNPay Sandbox, Cloudinary & ReactJS SPA", new[] {
                "Bài 12: Ký số HMAC-SHA512 & Xử lý Callback VNPay Sandbox",
                "Bài 13: Upload Video/PDF lên Cloudinary CDN",
                "Bài 14: Kết nối ReactJS 18, Redux Toolkit & Axios Interceptors"
            })
        );

        var cur2 = await AddCurriculumAsync(context, c2.Id,
            ("Chương 1: Độ phức tạp Thuật toán, Mảng & Danh sách liên kết", new[] {
                "Bài 1: Đánh giá độ phức tạp thời gian & không gian (Big-O Notation)",
                "Bài 2: Kỹ thuật Mảng (Two Pointers & Sliding Window)",
                "Bài 3: Danh sách liên kết đơn & đôi (Singly & Doubly Linked List)",
                "Bài 4: Bài tập thực hành: Đảo ngược & Phát hiện chu trình Linked List"
            }),
            ("Chương 2: Ngăn xếp (Stack), Hàng đợi (Queue) & Đệ quy", new[] {
                "Bài 5: Cấu trúc Stack & Bài toán kiểm tra ngoặc hợp lệ",
                "Bài 6: Cấu trúc Queue, Deque & Hàng đợi ưu tiên",
                "Bài 7: Tư duy Đệ quy (Recursion) & Quay lui (Backtracking)",
                "Bài 8: Bài tập thực hành: Sinh hoán vị & Bài toán N-Queens"
            }),
            ("Chương 3: Cấu trúc Cây (Tree), Heap & Đồ thị (Graph)", new[] {
                "Bài 9: Cây nhị phân tìm kiếm (Binary Search Tree - BST)",
                "Bài 10: Duyệt cây Preorder, Inorder, Postorder & Level-Order",
                "Bài 11: Biểu diễn Đồ thị & Thuật toán duyệt BFS / DFS",
                "Bài 12: Đường đi ngắn nhất trên đồ thị với thuật toán Dijkstra"
            }),
            ("Chương 4: Sắp xếp, Tìm kiếm, Tham lam & Quy hoạch động", new[] {
                "Bài 13: QuickSort, MergeSort & Tìm kiếm nhị phân (Binary Search)",
                "Bài 14: Kỹ thuật Tham lam (Greedy Algorithm) & Bài toán lập lịch",
                "Bài 15: Nhập môn Quy hoạch động (Memoization vs Tabulation)",
                "Bài 16: Bài toán Balo (Knapsack) & Dãy con tăng dài nhất (LIS)"
            })
        );

        var cur3 = await AddCurriculumAsync(context, c3.Id,
            ("Chương 1: Nhập môn C++ & Cấu trúc điều khiển", new[] {
                "Bài 1: Cài đặt trình biên dịch g++/MinGW & Chương trình đầu tiên",
                "Bài 2: Kiểu dữ liệu, Biến, Hằng số & Nhập xuất cin/cout",
                "Bài 3: Câu lệnh rẽ nhánh if-else, switch-case",
                "Bài 4: Vòng lặp for, while, do-while & Break/Continue"
            }),
            ("Chương 2: Hàm, Mảng, Chuỗi & Con trỏ (Pointers)", new[] {
                "Bài 5: Định nghĩa Hàm, Truyền tham trị & Truyền tham chiếu",
                "Bài 6: Mảng 1 chiều, Mảng 2 chiều & Chuỗi std::string",
                "Bài 7: Con trỏ (Pointer), Cấp phát bộ nhớ động new/delete",
                "Bài 8: Smart Pointers (unique_ptr, shared_ptr) trong C++ hiện đại"
            }),
            ("Chương 3: Lập trình Hướng đối tượng (OOP) trong C++", new[] {
                "Bài 9: Class, Object, Constructor & Destructor",
                "Bài 10: Tính đóng gói (Encapsulation) & Operator Overloading",
                "Bài 11: Tính kế thừa (Inheritance) & Đa hình (Virtual Functions)",
                "Bài 12: Lớp trừu tượng & Template tổng quát hóa mã nguồn"
            }),
            ("Chương 4: Làm chủ Thư viện chuẩn C++ STL", new[] {
                "Bài 13: Containers tuần tự: vector, deque, list",
                "Bài 14: Containers liên kết: set, map, unordered_map",
                "Bài 15: Thuật toán STL: sort, lower_bound, priority_queue"
            })
        );

        var cur4 = await AddCurriculumAsync(context, c4.Id,
            ("Chương 1: Nền tảng Ngôn ngữ Java & JVM", new[] {
                "Bài 1: Kiến trúc JVM, JRE, JDK & Chương trình Java đầu tiên",
                "Bài 2: Kiểu dữ liệu nguyên thủy, Wrapper Classes & String Pool",
                "Bài 3: Cấu trúc điều khiển, Vòng lặp & Mảng trong Java",
                "Bài 4: Phương thức (Methods) & Nạp chồng (Overloading)"
            }),
            ("Chương 2: Lập trình Hướng đối tượng (Java OOP)", new[] {
                "Bài 5: Class, Object, Access Modifiers & Từ khóa static/final",
                "Bài 6: Tính kế thừa (extends) & Ghi đè phương thức (@Override)",
                "Bài 7: Abstract Class vs Interface & Tính đa hình động",
                "Bài 8: Nguyên lý SOLID trong thiết kế lớp Java"
            }),
            ("Chương 3: Collections Framework, Generics & Exception", new[] {
                "Bài 9: List (ArrayList, LinkedList), Set & Map (HashMap)",
                "Bài 10: Generics & Wildcards an toàn kiểu dữ liệu",
                "Bài 11: Xử lý ngoại lệ Checked/Unchecked & Custom Exception"
            }),
            ("Chương 4: Java Hiện Đại (Lambda, Streams) & JDBC", new[] {
                "Bài 12: Functional Interface, Lambda Expressions & Optional",
                "Bài 13: Xử lý tập dữ liệu mạnh mẽ với Java Stream API",
                "Bài 14: Kết nối và truy vấn cơ sở dữ liệu với JDBC"
            })
        );

        var cur5 = await AddCurriculumAsync(context, c5.Id,
            ("Chương 1: ReactJS 18 & Tư duy Component", new[] {
                "Bài 1: Cơ chế Virtual DOM, JSX & Props/State",
                "Bài 2: Vòng đời Component với useEffect & Cleanup Function",
                "Bài 3: Tối ưu render với useMemo, useCallback & React.memo"
            }),
            ("Chương 2: Custom Hooks & Điều hướng SPA", new[] {
                "Bài 4: Xây dựng Custom Hooks (useDebounce, useFetch)",
                "Bài 5: React Router v6, Nested Routes & Protected Routes",
                "Bài 6: Xử lý Form nâng cao & Validation phía Client"
            }),
            ("Chương 3: Quản lý State tập trung với Redux Toolkit", new[] {
                "Bài 7: Kiến trúc Flux & Cấu hình Redux Store",
                "Bài 8: Tạo Slice, Reducers & Actions với createSlice",
                "Bài 9: Xử lý bất đồng bộ với createAsyncThunk"
            }),
            ("Chương 4: Kết nối RESTful API & Triển khai Production", new[] {
                "Bài 10: Thiết lập Axios Client & Request Interceptors",
                "Bài 11: Xử lý Refresh Token Queue khi nhiều API cùng trả 401",
                "Bài 12: Đóng gói tối ưu Bundle với Vite & Tailwind CSS"
            })
        );

        var cur6 = await AddCurriculumAsync(context, c6.Id,
            ("Chương 1: Truy vấn SQL cơ bản & Tổng hợp dữ liệu", new[] {
                "Bài 1: Khởi tạo bảng, khóa chính/khóa ngoại & Ràng buộc dữ liệu",
                "Bài 2: Lọc dữ liệu nâng cao với WHERE, LIKE, IN, BETWEEN",
                "Bài 3: Nhóm và thống kê với GROUP BY, HAVING & Aggregate Functions",
                "Bài 4: Xử lý chuỗi, ngày giờ và giá trị NULL (COALESCE, CASE WHEN)"
            }),
            ("Chương 2: Kết nối bảng (JOIN), Subquery & CTE", new[] {
                "Bài 5: INNER JOIN, LEFT JOIN, RIGHT JOIN & FULL OUTER JOIN",
                "Bài 6: Truy vấn lồng (Subquery) & Correlated Subquery",
                "Bài 7: Viết truy vấn sạch với CTE (Common Table Expressions)",
                "Bài 8: Phân tích dữ liệu chuyên sâu với Window Functions (ROW_NUMBER, RANK)"
            }),
            ("Chương 3: Chuẩn hóa 3NF, Transaction & Tối ưu hiệu năng", new[] {
                "Bài 9: Chuẩn hóa lược đồ CSDL qua các dạng chuẩn 1NF, 2NF, 3NF",
                "Bài 10: Transaction ACID & Mức cô lập (Isolation Levels)",
                "Bài 11: Chiến lược đánh Clustered & Non-Clustered Index",
                "Bài 12: Đọc Execution Plan & Khắc phục truy vấn chậm"
            })
        );

        var cur7 = await AddCurriculumAsync(context, c7.Id,
            ("Chương 1: Nền tảng Python & Xử lý dữ liệu", new[] {
                "Bài 1: Cú pháp Python, List Comprehension & Dictionary",
                "Bài 2: Tính toán ma trận tốc độ cao với NumPy",
                "Bài 3: Làm sạch và biến đổi dữ liệu bảng với Pandas DataFrame",
                "Bài 4: Trực quan hóa dữ liệu phân tích bằng Matplotlib & Seaborn"
            }),
            ("Chương 2: Học có giám sát (Supervised Learning)", new[] {
                "Bài 5: Quy trình huấn luyện: Train/Validation/Test Split & Feature Scaling",
                "Bài 6: Hồi quy tuyến tính (Linear Regression) dự đoán giá trị",
                "Bài 7: Phân loại với Logistic Regression, Decision Tree & Random Forest"
            }),
            ("Chương 3: Đánh giá, Tinh chỉnh & Triển khai Mô hình", new[] {
                "Bài 8: Confusion Matrix, Precision, Recall, F1-Score & ROC-AUC",
                "Bài 9: Chống Overfitting với Cross-Validation & Hyperparameter Tuning",
                "Bài 10: Xuất mô hình (.pkl) và tích hợp API dự đoán thực tế"
            })
        );

        var cur8 = await AddCurriculumAsync(context, c8.Id,
            ("Chương 1: Container hóa ứng dụng với Docker", new[] {
                "Bài 1: Kiến trúc Docker Engine, Image, Container & Volume",
                "Bài 2: Viết Multi-stage Dockerfile tối ưu cho ASP.NET Core",
                "Bài 3: Đóng gói ReactJS với Nginx Reverse Proxy"
            }),
            ("Chương 2: Docker Compose & Mạng nội bộ", new[] {
                "Bài 4: Điều phối Backend, Frontend & SQL Server với Docker Compose",
                "Bài 5: Quản lý biến môi trường, Secrets & Healthcheck"
            }),
            ("Chương 3: Tự động hóa CI/CD & Nhập môn Kubernetes", new[] {
                "Bài 6: Xây dựng Pipeline Build & Test tự động trên GitHub Actions",
                "Bài 7: Push Docker Image tự động lên Registry",
                "Bài 8: Triển khai Pod, Deployment & Service trên Kubernetes"
            })
        );

        var cur9 = await AddCurriculumAsync(context, c9.Id,
            ("Chương 1: Ngôn ngữ Dart & Giao diện Flutter", new[] {
                "Bài 1: Cú pháp Dart, Null Safety & Lập trình bất đồng bộ Future/Stream",
                "Bài 2: StatelessWidget, StatefulWidget & Cây giao diện Widget Tree",
                "Bài 3: Thiết kế giao diện Responsive chuẩn Material 3"
            }),
            ("Chương 2: Điều hướng & Quản lý trạng thái", new[] {
                "Bài 4: Điều hướng đa màn hình với GoRouter",
                "Bài 5: Quản lý State hiện đại với Riverpod"
            }),
            ("Chương 3: Tích hợp API LMS & Lưu trữ cục bộ", new[] {
                "Bài 6: Gọi RESTful API với Dio & Đính kèm JWT Interceptor",
                "Bài 7: Lưu trữ dữ liệu Offline với SQLite / SharedPreferences",
                "Bài 8: Đóng gói APK/IPA chuẩn bị phát hành lên Store"
            })
        );

        var cur10 = await AddCurriculumAsync(context, c10.Id,
            ("Chương 1: Hệ thống kiểu dữ liệu TypeScript", new[] {
                "Bài 1: Interface vs Type Alias, Union & Intersection Types",
                "Bài 2: Generics, Constraints & Type Guards an toàn",
                "Bài 3: Làm chủ Utility Types (Partial, Pick, Omit, Record)"
            }),
            ("Chương 2: Kiến trúc sạch trong React + TypeScript", new[] {
                "Bài 4: Typing cho React Props, Events & Custom Hooks",
                "Bài 5: Xác thực dữ liệu Runtime từ API với Zod",
                "Bài 6: Tách lớp API Service, Domain Model & UI Component"
            })
        );

        var cur11 = await AddCurriculumAsync(context, c11.Id,
            ("Chương 1: Các lỗ hổng phổ biến OWASP Top 10", new[] {
                "Bài 1: Phòng chống SQL Injection bằng Parameterized Query / EF Core",
                "Bài 2: Cơ chế tấn công XSS, CSRF và cách bảo vệ trên SPA",
                "Bài 3: Ngăn chặn Broken Access Control (IDOR) & Mass Assignment"
            }),
            ("Chương 2: Kiến trúc Xác thực & Bảo vệ API", new[] {
                "Bài 4: Mã hóa mật khẩu BCrypt, Argon2 & Quản lý Secret Key",
                "Bài 5: Bảo mật JWT, Refresh Token Rotation & HttpOnly Cookie",
                "Bài 6: Cấu hình CORS chuẩn, Rate Limiting & Security Headers"
            })
        );

        var cur12 = await AddCurriculumAsync(context, c12.Id,
            ("Chương 1: Thành thạo Git trong dự án thực tế", new[] {
                "Bài 1: Vòng đời Commit, Staging Area & Git History",
                "Bài 2: Chiến lược rẽ nhánh GitFlow vs Trunk-Based Development",
                "Bài 3: Xử lý Merge Conflict, Rebase & Cherry-pick an toàn"
            }),
            ("Chương 2: Cộng tác trên GitHub & Agile/Scrum", new[] {
                "Bài 4: Quy trình Pull Request, Code Review & Branch Protection",
                "Bài 5: Quản lý Sprint, Backlog & Issue Tracking theo Scrum"
            })
        );

        // 5. Quizzes & Questions cho nhiều khóa học
        var quiz1 = new Quiz { SectionId = cur1.Sections[2].Id, Title = "Bài kiểm tra Chương 3: Bảo mật JWT & RESTful API", DurationMinutes = 10, PassScore = 6.0 };
        var quiz2a = new Quiz { SectionId = cur2.Sections[2].Id, Title = "Kiểm tra giữa khóa DSA: Stack, Queue, Tree & Graph", DurationMinutes = 15, PassScore = 6.0 };
        var quiz2b = new Quiz { SectionId = cur2.Sections[3].Id, Title = "Kiểm tra cuối khóa DSA: Sắp xếp & Quy hoạch động", DurationMinutes = 15, PassScore = 6.0 };
        var quiz3 = new Quiz { SectionId = cur3.Sections[3].Id, Title = "Bài kiểm tra C++ OOP & Thư viện chuẩn STL", DurationMinutes = 12, PassScore = 6.0 };
        var quiz4 = new Quiz { SectionId = cur4.Sections[3].Id, Title = "Bài kiểm tra Java OOP & Collections Framework", DurationMinutes = 12, PassScore = 6.0 };
        var quiz5 = new Quiz { SectionId = cur5.Sections[2].Id, Title = "Bài kiểm tra ReactJS 18 & Redux Toolkit", DurationMinutes = 10, PassScore = 6.0 };
        var quiz6 = new Quiz { SectionId = cur6.Sections[2].Id, Title = "Bài kiểm tra SQL Nâng cao & Tối ưu Index", DurationMinutes = 12, PassScore = 6.0 };
        var quiz7 = new Quiz { SectionId = cur7.Sections[2].Id, Title = "Bài kiểm tra cuối khóa: Python & Machine Learning", DurationMinutes = 15, PassScore = 6.0 };

        context.Quizzes.AddRange(quiz1, quiz2a, quiz2b, quiz3, quiz4, quiz5, quiz6, quiz7);
        await context.SaveChangesAsync();

        context.Questions.AddRange(
            // Quiz 1 (ASP.NET Core JWT)
            new Question { QuizId = quiz1.Id, Content = "Cấu trúc một chuỗi JSON Web Token (JWT) chuẩn gồm bao nhiêu phần ngăn cách bởi dấu chấm?", OptionA = "2 phần (Header.Payload)", OptionB = "3 phần (Header.Payload.Signature)", OptionC = "4 phần (Header.Payload.Salt.Signature)", OptionD = "1 phần mã hóa Base64 duy nhất", CorrectOption = "B" },
            new Question { QuizId = quiz1.Id, Content = "Mã trạng thái HTTP nào biểu thị người dùng đã đăng nhập nhưng KHÔNG đủ quyền truy cập tài nguyên?", OptionA = "400 Bad Request", OptionB = "401 Unauthorized", OptionC = "403 Forbidden", OptionD = "404 Not Found", CorrectOption = "C" },
            new Question { QuizId = quiz1.Id, Content = "Thuộc tính ClockSkew = TimeSpan.Zero trong cấu hình JWT Bearer có tác dụng gì?", OptionA = "Tăng thời gian sống của Token thêm 5 phút", OptionB = "Loại bỏ độ trễ mặc định 5 phút khi kiểm tra hết hạn Token", OptionC = "Tắt kiểm tra chữ ký số của Token", OptionD = "Tự động gia hạn Token trên trình duyệt", CorrectOption = "B" },
            new Question { QuizId = quiz1.Id, Content = "Vì sao không nên nhận trực tiếp Entity của EF Core làm tham số [FromBody] trong Controller?", OptionA = "Tránh lỗ hổng Mass Assignment / Over-posting và tách biệt mô hình dữ liệu", OptionB = "Vì Entity Framework không hỗ trợ JSON", OptionC = "Vì làm chậm tốc độ biên dịch C#", OptionD = "Vì không thể dùng async/await với Entity", CorrectOption = "A" },
            new Question { QuizId = quiz1.Id, Content = "Thuật toán nào phù hợp để băm (hash) mật khẩu người dùng một chiều trước khi lưu CSDL?", OptionA = "Base64", OptionB = "MD5 không muối", OptionC = "BCrypt / PBKDF2", OptionD = "AES-256 mã hóa hai chiều", CorrectOption = "C" },

            // Quiz 2a (DSA)
            new Question { QuizId = quiz2a.Id, Content = "Cấu trúc dữ liệu nào hoạt động theo nguyên tắc LIFO (Vào sau ra trước)?", OptionA = "Queue", OptionB = "Stack", OptionC = "Linked List", OptionD = "Binary Tree", CorrectOption = "B" },
            new Question { QuizId = quiz2a.Id, Content = "Thuật toán duyệt đồ thị theo chiều rộng (BFS) sử dụng cấu trúc dữ liệu nào?", OptionA = "Stack", OptionB = "Queue", OptionC = "Hash Table", OptionD = "Min-Heap", CorrectOption = "B" },
            new Question { QuizId = quiz2a.Id, Content = "Độ phức tạp thời gian tìm kiếm trung bình trên Cây nhị phân tìm kiếm cân bằng (Balanced BST) là?", OptionA = "O(1)", OptionB = "O(log n)", OptionC = "O(n)", OptionD = "O(n^2)", CorrectOption = "B" },

            // Quiz 2b (DSA 2)
            new Question { QuizId = quiz2b.Id, Content = "Độ phức tạp thời gian trong trường hợp xấu nhất của thuật toán MergeSort là?", OptionA = "O(n)", OptionB = "O(n log n)", OptionC = "O(n^2)", OptionD = "O(log n)", CorrectOption = "B" },
            new Question { QuizId = quiz2b.Id, Content = "Điều kiện tiên quyết để áp dụng Tìm kiếm nhị phân (Binary Search) trên một mảng là gì?", OptionA = "Mảng có số phần tử chẵn", OptionB = "Mảng phải được sắp xếp trước", OptionC = "Mảng không có số âm", OptionD = "Mảng phải là danh sách liên kết", CorrectOption = "B" },

            // Quiz 3 (C++ STL)
            new Question { QuizId = quiz3.Id, Content = "Trong C++ STL, container nào lưu trữ các phần tử KHÔNG trùng lặp và luôn tự động sắp xếp tăng dần?", OptionA = "std::vector", OptionB = "std::set", OptionC = "std::queue", OptionD = "std::stack", CorrectOption = "B" },
            new Question { QuizId = quiz3.Id, Content = "Từ khóa nào trong C++ được dùng để khai báo hàm ảo hỗ trợ tính đa hình động (Runtime Polymorphism)?", OptionA = "static", OptionB = "virtual", OptionC = "inline", OptionD = "constexpr", CorrectOption = "B" },

            // Quiz 4 (Java OOP)
            new Question { QuizId = quiz4.Id, Content = "Trong Java, một lớp (class) có thể kế thừa (extends) tối đa bao nhiêu lớp cha?", OptionA = "1 lớp cha duy nhất", OptionB = "2 lớp cha", OptionC = "Không giới hạn", OptionD = "Tối đa 5 lớp cha", CorrectOption = "A" },
            new Question { QuizId = quiz4.Id, Content = "Cấu trúc nào trong Java Collections lưu trữ cặp khóa - giá trị (Key-Value) với thời gian truy xuất trung bình O(1)?", OptionA = "ArrayList", OptionB = "HashMap", OptionC = "LinkedList", OptionD = "TreeSet", CorrectOption = "B" },

            // Quiz 5 (ReactJS)
            new Question { QuizId = quiz5.Id, Content = "Hook nào trong ReactJS dùng để thực thi các side-effect như gọi API sau khi component render?", OptionA = "useState", OptionB = "useEffect", OptionC = "useMemo", OptionD = "useId", CorrectOption = "B" },
            new Question { QuizId = quiz5.Id, Content = "Trong Redux Toolkit, hàm nào được dùng để tạo đồng thời action creators và reducer?", OptionA = "createSlice", OptionB = "combineReducers", OptionC = "useReducer", OptionD = "createContext", CorrectOption = "A" },

            // Quiz 6 (SQL)
            new Question { QuizId = quiz6.Id, Content = "Mệnh đề nào trong SQL dùng để lọc kết quả SAU KHI đã gom nhóm bằng GROUP BY?", OptionA = "WHERE", OptionB = "HAVING", OptionC = "ORDER BY", OptionD = "DISTINCT", CorrectOption = "B" },
            new Question { QuizId = quiz6.Id, Content = "Loại JOIN nào trả về toàn bộ bản ghi ở bảng bên trái và các bản ghi khớp ở bảng bên phải?", OptionA = "INNER JOIN", OptionB = "LEFT JOIN", OptionC = "RIGHT JOIN", OptionD = "CROSS JOIN", CorrectOption = "B" },

            // Quiz 7 (Python ML)
            new Question { QuizId = quiz7.Id, Content = "Thư viện Python nào chuyên dùng để xử lý dữ liệu dạng bảng (DataFrame)?", OptionA = "Pandas", OptionB = "Flask", OptionC = "Pygame", OptionD = "Tkinter", CorrectOption = "A" },
            new Question { QuizId = quiz7.Id, Content = "Chỉ số nào kết hợp trung bình điều hòa giữa Precision và Recall?", OptionA = "MSE", OptionB = "F1-Score", OptionC = "R-Squared", OptionD = "Learning Rate", CorrectOption = "B" }
        );

        // 6. Enrollments & Progresses (student@elearning.vn đang học 6 khóa với tiến độ đa dạng!)
        async Task<Enrollment> EnrollWithProgressAsync(User user, Course course, List<Lesson> lessons, int completedCount, decimal paidAmount, string paymentStatus, int daysAgo)
        {
            double pct = lessons.Count > 0 ? Math.Round((double)completedCount / lessons.Count * 100.0, 2) : 0;
            var enrollment = new Enrollment
            {
                UserId = user.Id,
                CourseId = course.Id,
                PaidAmount = paidAmount,
                PaymentStatus = paymentStatus,
                ProgressPercent = pct,
                EnrolledAt = DateTime.UtcNow.AddDays(-daysAgo)
            };
            context.Enrollments.Add(enrollment);
            await context.SaveChangesAsync();

            for (int k = 0; k < Math.Min(completedCount, lessons.Count); k++)
            {
                context.LessonProgresses.Add(new LessonProgress
                {
                    EnrollmentId = enrollment.Id,
                    LessonId = lessons[k].Id,
                    IsCompleted = true,
                    CompletedAt = DateTime.UtcNow.AddDays(-Math.Max(1, daysAgo - k))
                });
            }
            await context.SaveChangesAsync();
            return enrollment;
        }

        // Student 1 (student@elearning.vn): 6 khóa đang học
        var e_s1_c1 = await EnrollWithProgressAsync(student1, c1, cur1.Lessons, 7, 0, "Free", 14);         // 7/14 = 50%
        var e_s1_c2 = await EnrollWithProgressAsync(student1, c2, cur2.Lessons, 6, 0, "Free", 12);         // 6/16 = 37.5%
        var e_s1_c3 = await EnrollWithProgressAsync(student1, c3, cur3.Lessons, 4, 199000, "Paid", 10);    // 4/15 = 26.67%
        var e_s1_c5 = await EnrollWithProgressAsync(student1, c5, cur5.Lessons, 9, 399000, "Paid", 9);     // 9/12 = 75%
        var e_s1_c7 = await EnrollWithProgressAsync(student1, c7, cur7.Lessons, 10, 0, "Free", 8);         // 10/10 = 100%
        var e_s1_c11 = await EnrollWithProgressAsync(student1, c11, cur11.Lessons, 0, 0, "Free", 1);       // 0/6 = 0%

        // Student 2 (lan.pham@elearning.vn): 3 khóa
        var e_s2_c6 = await EnrollWithProgressAsync(student2, c6, cur6.Lessons, 8, 450000, "Paid", 11);    // 8/12 = 66.67%
        var e_s2_c4 = await EnrollWithProgressAsync(student2, c4, cur4.Lessons, 5, 349000, "Paid", 6);     // 5/14 = 35.71%
        var e_s2_c1 = await EnrollWithProgressAsync(student2, c1, cur1.Lessons, 3, 0, "Free", 4);          // 3/14 = 21.43%

        // Student 3 (huy.tran@elearning.vn): 3 khóa
        var e_s3_c8 = await EnrollWithProgressAsync(student3, c8, cur8.Lessons, 3, 499000, "Paid", 7);     // 3/8 = 37.5%
        var e_s3_c9 = await EnrollWithProgressAsync(student3, c9, cur9.Lessons, 2, 549000, "Paid", 5);     // 2/8 = 25%
        var e_s3_c10 = await EnrollWithProgressAsync(student3, c10, cur10.Lessons, 3, 350000, "Paid", 2);  // 3/6 = 50%

        // 7. PaymentTransactions (7 giao dịch VNPay thành công = 2,795,000 VNĐ)
        context.PaymentTransactions.AddRange(
            new PaymentTransaction { EnrollmentId = e_s1_c3.Id, TxnRef = "LMS20261125081201", VnpTransactionNo = "14678102", Amount = 199000, BankCode = "NCB", Status = "Success", CreatedAt = DateTime.UtcNow.AddDays(-10), PaidAt = DateTime.UtcNow.AddDays(-10) },
            new PaymentTransaction { EnrollmentId = e_s1_c5.Id, TxnRef = "LMS20261126091501", VnpTransactionNo = "14682910", Amount = 399000, BankCode = "NCB", Status = "Success", CreatedAt = DateTime.UtcNow.AddDays(-9), PaidAt = DateTime.UtcNow.AddDays(-9) },
            new PaymentTransaction { EnrollmentId = e_s2_c6.Id, TxnRef = "LMS20261124142233", VnpTransactionNo = "14681042", Amount = 450000, BankCode = "VCB", Status = "Success", CreatedAt = DateTime.UtcNow.AddDays(-11), PaidAt = DateTime.UtcNow.AddDays(-11) },
            new PaymentTransaction { EnrollmentId = e_s2_c4.Id, TxnRef = "LMS20261129164509", VnpTransactionNo = "14686120", Amount = 349000, BankCode = "BIDV", Status = "Success", CreatedAt = DateTime.UtcNow.AddDays(-6), PaidAt = DateTime.UtcNow.AddDays(-6) },
            new PaymentTransaction { EnrollmentId = e_s3_c8.Id, TxnRef = "LMS20261128110519", VnpTransactionNo = "14684521", Amount = 499000, BankCode = "TCB", Status = "Success", CreatedAt = DateTime.UtcNow.AddDays(-7), PaidAt = DateTime.UtcNow.AddDays(-7) },
            new PaymentTransaction { EnrollmentId = e_s3_c9.Id, TxnRef = "LMS20261130084112", VnpTransactionNo = "14690118", Amount = 549000, BankCode = "MB", Status = "Success", CreatedAt = DateTime.UtcNow.AddDays(-5), PaidAt = DateTime.UtcNow.AddDays(-5) },
            new PaymentTransaction { EnrollmentId = e_s3_c10.Id, TxnRef = "LMS20261203193045", VnpTransactionNo = "14692380", Amount = 350000, BankCode = "NCB", Status = "Success", CreatedAt = DateTime.UtcNow.AddDays(-2), PaidAt = DateTime.UtcNow.AddDays(-2) }
        );

        // 8. QuizAttempts
        context.QuizAttempts.AddRange(
            new QuizAttempt { UserId = student1.Id, QuizId = quiz7.Id, Score = 10.0, CorrectCount = 2, TotalQuestions = 2, IsPassed = true, SubmittedAt = DateTime.UtcNow.AddDays(-3) },
            new QuizAttempt { UserId = student1.Id, QuizId = quiz5.Id, Score = 10.0, CorrectCount = 2, TotalQuestions = 2, IsPassed = true, SubmittedAt = DateTime.UtcNow.AddDays(-2) }
        );

        // 9. Reviews
        context.Reviews.AddRange(
            new Review { UserId = student1.Id, CourseId = c1.Id, Rating = 5, Comment = "Giáo trình 14 bài cực kỳ bài bản, đi từ kiến trúc 3-Layer, EF Core đến JWT Refresh Token Rotation!" },
            new Review { UserId = student2.Id, CourseId = c1.Id, Rating = 5, Comment = "Có sẵn tài liệu PDF và bài trắc nghiệm sau chương rất dễ ôn tập." },
            new Review { UserId = student1.Id, CourseId = c2.Id, Rating = 5, Comment = "Lộ trình Cấu trúc dữ liệu & Giải thuật 16 bài giống chuẩn CodeLearn, dễ hiểu phần Tree, Graph và DP." },
            new Review { UserId = student1.Id, CourseId = c3.Id, Rating = 5, Comment = "Phần Con trỏ và C++ STL giải thích kỹ, giúp mình làm bài tập thuật toán nhanh hơn nhiều." },
            new Review { UserId = student1.Id, CourseId = c5.Id, Rating = 5, Comment = "Redux Toolkit và Axios Queue giúp xử lý 401 mượt mà không bị lặp request." },
            new Review { UserId = student2.Id, CourseId = c6.Id, Rating = 5, Comment = "Phần Window Functions, CTE và Execution Plan rất thực chiến cho người làm Backend." },
            new Review { UserId = student1.Id, CourseId = c7.Id, Rating = 5, Comment = "Mình đã hoàn thành 100% khóa học và đạt 10/10 bài kiểm tra cuối khóa!" },
            new Review { UserId = student3.Id, CourseId = c8.Id, Rating = 5, Comment = "Biết cách viết Multi-stage Dockerfile và GitHub Actions CI/CD ngay sau khóa học." }
        );

        // 10. LessonComments (Q&A)
        var q1 = new LessonComment { LessonId = cur1.Lessons[8].Id, UserId = student1.Id, Content = "Thầy cho em hỏi khi Access Token hết hạn thì Refresh Token nên lưu ở đâu để an toàn hơn ạ?" };
        var q2 = new LessonComment { LessonId = cur2.Lessons[10].Id, UserId = student1.Id, Content = "Khi nào nên ưu tiên dùng BFS thay vì DFS khi tìm đường đi ngắn nhất trên đồ thị không trọng số ạ?" };
        var q3 = new LessonComment { LessonId = cur5.Lessons[7].Id, UserId = student1.Id, Content = "Khi nào mình nên dùng Redux Toolkit thay cho React Context API ạ?" };
        context.LessonComments.AddRange(q1, q2, q3);
        await context.SaveChangesAsync();

        context.LessonComments.AddRange(
            new LessonComment { LessonId = cur1.Lessons[8].Id, UserId = instructor1.Id, ParentCommentId = q1.Id, Content = "Trong môi trường production nên lưu Refresh Token trong HttpOnly + Secure Cookie kết hợp cơ chế Token Rotation để chống XSS và đánh cắp phiên." },
            new LessonComment { LessonId = cur2.Lessons[10].Id, UserId = instructor3.Id, ParentCommentId = q2.Id, Content = "Với đồ thị không trọng số, BFS luôn đảm bảo tìm ra đường đi ngắn nhất ngay lần đầu chạm đích vì nó duyệt loang theo từng mức (level)." },
            new LessonComment { LessonId = cur5.Lessons[7].Id, UserId = instructor2.Id, ParentCommentId = q3.Id, Content = "Context phù hợp với state ít thay đổi (theme, ngôn ngữ), còn Redux Toolkit tối ưu hơn khi state toàn cục lớn và cập nhật liên tục." }
        );

        await context.SaveChangesAsync();
    }
}
