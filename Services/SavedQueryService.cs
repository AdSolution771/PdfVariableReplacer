using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using PdfVariableReplacer.Models;

namespace PdfVariableReplacer.Services
{
    public class SavedQueryService
    {
        private readonly string _filePath;

        public SavedQueryService()
        {
            _filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "saved_queries.json");
            if (!File.Exists(_filePath))
            {
                File.WriteAllText(_filePath, "[]");
            }
            else
            {
                // Simple migration: Assign GUIDs to any query that managed to get saved with an empty ID
                _ = Task.Run(async () => {
                    var queries = await GetQueriesAsync();
                    bool changed = false;
                    foreach (var q in queries)
                    {
                        if (string.IsNullOrWhiteSpace(q.Id))
                        {
                            q.Id = Guid.NewGuid().ToString();
                            changed = true;
                        }
                    }
                    if (changed) await SaveToFileAsync(queries);
                });
            }
        }

        public async Task<List<SavedQuery>> GetQueriesAsync()
        {
            try
            {
                var json = await File.ReadAllTextAsync(_filePath);
                return JsonSerializer.Deserialize<List<SavedQuery>>(json) ?? new List<SavedQuery>();
            }
            catch
            {
                return new List<SavedQuery>();
            }
        }

        public async Task<SavedQuery?> GetQueryAsync(string id)
        {
            var queries = await GetQueriesAsync();
            return queries.FirstOrDefault(q => q.Id == id);
        }

        public async Task SaveQueryAsync(SavedQuery query)
        {
            var queries = await GetQueriesAsync();
            var existing = queries.FirstOrDefault(q => q.Id == query.Id);
            
            if (existing != null)
            {
                existing.Name = query.Name;
                existing.Model = query.Model;
                existing.GeneratedQuery = query.GeneratedQuery;
                existing.CreatedAt = DateTime.Now;
            }
            else
            {
                queries.Add(query);
            }

            await SaveToFileAsync(queries);
        }

        public async Task DeleteQueryAsync(string id)
        {
            var queries = await GetQueriesAsync();
            var query = queries.FirstOrDefault(q => q.Id == id);
            if (query != null)
            {
                queries.Remove(query);
                await SaveToFileAsync(queries);
            }
        }

        private async Task SaveToFileAsync(List<SavedQuery> queries)
        {
            var json = JsonSerializer.Serialize(queries, new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(_filePath, json);
        }
    }
}
