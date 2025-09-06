using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using StackExchange.Redis;

namespace learningapp.Pages;

public class IndexModel : PageModel
{
    public List<Course> Courses=new List<Course>();
    private readonly ILogger<IndexModel> _logger;
    private IConfiguration _configuration;
    public IndexModel(ILogger<IndexModel> logger,IConfiguration configuration)
    {
        _logger = logger;
        _configuration=configuration;
    }

    public void OnGet()
    {
        _logger.LogInformation("OnGet method invoked");

        string redisConnectionString = _configuration.GetConnectionString("REDIS_CONNECTIONSTRING")!;

        ConnectionMultiplexer redis = ConnectionMultiplexer.Connect(redisConnectionString);
        IDatabase db = redis.GetDatabase();

        if (db.KeyExists("Courses"))
        {
            long ListLength = db.ListLength("Courses");
            for (int i = 0; i < ListLength; i++)
            {
                string value = db.ListGetByIndex("Courses", i)!;
                Course course = JsonSerializer.Deserialize<Course>(value)!;
                Courses.Add(course);
            }
        }

        else
        {
            string connectionString = _configuration.GetConnectionString("AZURE_SQL_CONNECTIONSTRING")!;
            using var sqlConnection = new SqlConnection(connectionString);
            sqlConnection.Open();

            using var sqlCommand = new SqlCommand("SELECT CourseID, CourseName, Rating FROM Course;", sqlConnection);
            using var reader = sqlCommand.ExecuteReader();

            while (reader.Read())
            {

                Course course = new Course()
                {
                    CourseID = Convert.ToInt32(reader["CourseID"]),
                    CourseName = reader["CourseName"].ToString(),
                    Rating = Convert.ToDecimal(reader["Rating"])
                };

                db.ListLeftPush("Courses", JsonSerializer.Serialize(course));
                Courses.Add(course);
            }
        }
        
    }
}
