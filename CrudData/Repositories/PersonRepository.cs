using CrudData.Models;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Data;


namespace CrudData.Repositories
{
    public class PersonRepository : IPersonRepository
    {
        private readonly IConfiguration _configuration;
        private readonly string? _connectionstring;
        public PersonRepository(IConfiguration config)
        {
            _configuration = config;
            _connectionstring = _configuration.GetConnectionString("DefaultConnection");


        }
        public async Task AddPerson(Person person)
        {
            IDbConnection connection = new SqlConnection(_connectionstring);
            string sql = "INSERT INTO Person (Name, email, address) VALUES (@Name, @email, @address)";
            await connection.ExecuteAsync(sql, person);


        }
        public async Task UpdatePerson(Person person)
        {
            IDbConnection connection = new SqlConnection(_connectionstring);
            string sql = "UPDATE Person SET Name = @Name, email = @email, address = @address WHERE Id = @Id";
            await connection.ExecuteAsync(sql, person);


        }
        public async Task<IEnumerable<Person>> GetPeople()
        {
            IDbConnection connection = new SqlConnection(_connectionstring);
            string sql = "SELECT * FROM Person";
            return await connection.QueryAsync<Person>(sql);
        }
        public async Task<Person?> GetPersonById(int id)
        {
            IDbConnection connection = new SqlConnection(_connectionstring);
            string sql = "SELECT * FROM Person WHERE Id = @Id";
            return await connection.QueryFirstOrDefaultAsync<Person>(sql, new { Id = id });
        }
        public async Task DeletePerson(int id)
        {
            IDbConnection connection = new SqlConnection(_connectionstring);
            string sql = "DELETE FROM Persons WHERE Id = @Id";
            await connection.ExecuteAsync(sql, new { Id = id });
        }
    }
}
