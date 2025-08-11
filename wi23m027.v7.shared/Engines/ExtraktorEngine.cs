using Microsoft.Data.Sqlite;
using Newtonsoft.Json;
using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using wi23m027.v7.shared.Extensions;
using wi23m027.v7.shared.Models;

namespace wi23m027.v7.shared.Engines
{
    public class ExtraktorEngine : IExtraktorEngine
    {
        private readonly string _baseUrl;
        private readonly string _apiUrl;
        private readonly string _batchUrl;
        private readonly string _clientId;
        private readonly string _clientSecret;
        private readonly string _tenantId;
        private readonly string _connectionString;

        private string _accessToken = "";
        private DateTime _tokenExpiresAt = DateTime.MinValue;

        private readonly HttpClient _httpClient;

        private static readonly Dictionary<string, string> _systemUserIdCache = new();

        public ExtraktorEngine()
        {
            _baseUrl = Environment.GetEnvironmentVariable("D365_BASE_URL") ?? throw new Exception("Missing env var: D365_BASE_URL");
            _clientId = Environment.GetEnvironmentVariable("D365_CLIENT_ID") ?? throw new Exception("Missing env var: D365_CLIENT_ID");
            _clientSecret = Environment.GetEnvironmentVariable("D365_CLIENT_SECRET") ?? throw new Exception("Missing env var: D365_CLIENT_SECRET");
            _tenantId = Environment.GetEnvironmentVariable("D365_TENANT_ID") ?? throw new Exception("Missing env var: D365_TENANT_ID");
            _connectionString = Environment.GetEnvironmentVariable("AUDIT_CACHE_CONN") ?? "Data Source=audit_cache.db;";

            _apiUrl = $"{_baseUrl}/api/data/v9.0/audits";
            _batchUrl = $"{_baseUrl}/api/data/v9.0/$batch";
            _httpClient = new HttpClient();

            using var connection = new SqliteConnection(_connectionString);
            connection.Open();
            var command = connection.CreateCommand();
            command.CommandText = "CREATE TABLE IF NOT EXISTS AuditCache (auditid TEXT PRIMARY KEY, data TEXT)";
            command.ExecuteNonQuery();
            Console.WriteLine("Database initialized and AuditCache table created (if not exists).");
        }

        private async Task EnsureAuthorizedAsync()
        {
            if (!string.IsNullOrEmpty(_accessToken) && _tokenExpiresAt > DateTime.UtcNow.AddMinutes(1))
            {
                Console.WriteLine("Authorization still valid.");
                return;
            }

            Console.WriteLine("Fetching new access token...");

            var tokenEndpoint = $"https://login.microsoftonline.com/{_tenantId}/oauth2/v2.0/token";
            var form = new Dictionary<string, string>
        {
            {"client_id", _clientId},
            {"client_secret", _clientSecret},
            {"grant_type", "client_credentials"},
            {"scope", _baseUrl + "/.default"}
        };

            var response = await _httpClient.PostAsync(tokenEndpoint, new FormUrlEncodedContent(form));
            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadAsStringAsync();
            var json = JsonConvert.DeserializeObject<dynamic>(content);
            _accessToken = json.access_token;
            _tokenExpiresAt = DateTime.UtcNow.AddMinutes(25);

            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
            _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            Console.WriteLine("Authorization token received and set.");
        }

        public async Task<List<ArchiveAuditEntry>> GetAuditLogsAsync(DateTime from, DateTime to, bool fromCache = false,
            List<string>? userIds = null, List<string>? entityTypes = null, List<AuditOperation>? operations = null, List<AuditAction>? actions = null, int count = 10, bool resolveFields = false, string orderBy = "createdon", QueryOperator entityTypeQueryOperator = QueryOperator.IS)
        {
            Console.WriteLine($"[GetAuditLogsAsync] Loading from cache between {from} and {to}...");
            if (fromCache == true)
            {
                var cached = LoadFromCache(from, to, userIds, entityTypes, operations);
                if (cached.Any())
                {
                    Console.WriteLine($"[GetAuditLogsAsync] Found {cached.Count} cached entries. Returning top {count}.");
                    return cached.Take(count).ToList();
                }
            }

            Console.WriteLine("[GetAuditLogsAsync] Fetching from API...");

            var systemUserIds = new List<string>();
            await EnsureAuthorizedAsync();


            foreach (var item in userIds)
            {
                if (_systemUserIdCache.TryGetValue(item, out var cachedSysUserId))
                {
                    Console.WriteLine($"[GetAuditLogsViaBatchAsync] Using cached systemuserid for AAD ID '{item}': {cachedSysUserId}");
                    systemUserIds.Add(cachedSysUserId);
                    continue;
                }

                var requestUrl = $"{_baseUrl}/api/data/v9.0/systemusers?$select=systemuserid&$filter=azureactivedirectoryobjectid eq '{item}'";
                Console.WriteLine($"[GetAuditLogsViaBatchAsync] Requesting URL: {requestUrl}");

                try
                {
                    var response = await _httpClient.GetAsync(requestUrl);
                    response.EnsureSuccessStatusCode();

                    var content = await response.Content.ReadAsStringAsync();
                    var rawObject = JsonConvert.DeserializeObject<dynamic>(content);

                    var items = JsonConvert.DeserializeObject<List<dynamic>>(JsonConvert.SerializeObject(rawObject?.value ?? new List<dynamic>()));

                    if (items != null && items.Count > 0)
                    {
                        var sysUserId = Convert.ToString(items[0].systemuserid);
                        _systemUserIdCache[item] = sysUserId;
                        Console.WriteLine($"[GetAuditLogsViaBatchAsync] Retrieved systemuserid '{sysUserId}' for AAD ID '{item}'");
                        systemUserIds.Add(sysUserId);
                    }
                    else
                    {
                        Console.WriteLine($"[GetAuditLogsViaBatchAsync] No systemuserid found for AAD ID '{item}'. Skipping.");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[GetAuditLogsViaBatchAsync] Error retrieving user for AAD ID '{item}': {ex.Message}");
                }
            }
            if (systemUserIds.Count == 0)
                return new List<ArchiveAuditEntry>();
            var logs = await GetAuditLogsViaBatchAsync(from, to, resolveFields, systemUserIds, entityTypes, operations, actions, count, orderBy);
            SaveToCache(logs);
            return logs;
        }

        public async Task<List<AuditDetailModel>> GetAuditDetailsAsync(List<string> auditIds)
        {
            await EnsureAuthorizedAsync();
            Console.WriteLine($"[GetAuditDetailsAsync] Fetching details for {auditIds.Count} audit IDs...");

            var batchId = Guid.NewGuid().ToString();
            var boundary = $"batch_{batchId}";
            var sb = new StringBuilder();

            foreach (var auditId in auditIds)
            {
                sb.AppendLine($"--{boundary}");
                sb.AppendLine("Content-Type: application/http");
                sb.AppendLine("Content-Transfer-Encoding: binary");
                sb.AppendLine();
                sb.AppendLine($"GET {_apiUrl}({auditId})/Microsoft.Dynamics.CRM.RetrieveAuditDetails() HTTP/1.1");
                sb.AppendLine("Accept: application/json");
                sb.AppendLine();
            }
            sb.AppendLine($"--{boundary}--");

            var content = new StringContent(sb.ToString());
            content.Headers.Remove("Content-Type");
            content.Headers.TryAddWithoutValidation("Content-Type", $"multipart/mixed;boundary={boundary}");
            content.Headers.TryAddWithoutValidation("OData-MaxVersion", "4.0");
            content.Headers.TryAddWithoutValidation("OData-Version", "4.0");

            var response = await _httpClient.PostAsync(_batchUrl, content);
            if (!response.IsSuccessStatusCode)
            {
                Console.WriteLine($"[GetAuditDetailsAsync] Error: {response.StatusCode}");
                var strinf = response.Content.ReadAsStringAsync();
                Console.WriteLine(strinf);
                return new List<AuditDetailModel>();
            }

            var rawResponse = await response.Content.ReadAsStringAsync();
            var lines = rawResponse.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None)
                                   .Where(line => line.Trim().StartsWith("{") && line.Trim().EndsWith("}"))
                                   .Where(line => !line.Contains("\"error\"", StringComparison.OrdinalIgnoreCase))
                                   .ToList();

            Console.WriteLine($"[GetAuditDetailsAsync] Successfully parsed {lines.Count} audit details.");
            return lines.Select(JsonConvert.DeserializeObject<AuditDetailModel>).ToList();
        }

        private List<ArchiveAuditEntry> LoadFromCache(DateTime from, DateTime to, List<string>? userIds, List<string>? entityTypes, List<AuditOperation>? operations)
        {
            var result = new List<ArchiveAuditEntry>();

            if (to.Date > DateTime.Now.AddDays(-1))
            {
                return result;
            }

            using var connection = new SqliteConnection(_connectionString);
            connection.Open();
            var command = connection.CreateCommand();

            var filters = new List<string> { "1=1" };
            var parameters = new List<SqliteParameter>();

            filters.Add("json_extract(data, '$.TimeStamp') >= @from AND json_extract(data, '$.TimeStamp') <= @to");
            parameters.Add(new SqliteParameter("@from", from.ToString("o")));
            parameters.Add(new SqliteParameter("@to", to.ToString("o")));

            if (userIds != null && userIds.Any())
            {
                var placeholders = string.Join(",", userIds.Select((u, i) => $"@uid{i}"));
                filters.Add($"json_extract(data, '$.UserId') IN ({placeholders})");
                parameters.AddRange(userIds.Select((u, i) => new SqliteParameter($"@uid{i}", u)));
            }

            if (entityTypes != null && entityTypes.Any())
            {
                var placeholders = string.Join(",", entityTypes.Select((e, i) => $"@etype{i}"));
                filters.Add($"json_extract(data, '$.EntityType') IN ({placeholders})");
                parameters.AddRange(entityTypes.Select((e, i) => new SqliteParameter($"@etype{i}", e)));
            }

            if (operations != null && operations.Any())
            {
                var actionStrings = operations.Select(a => a.ToString()).ToList();
                var placeholders = string.Join(",", actionStrings.Select((a, i) => $"@act{i}"));
                filters.Add($"json_extract(data, '$.Action') IN ({placeholders})");
                parameters.AddRange(actionStrings.Select((a, i) => new SqliteParameter($"@act{i}", a)));
            }

            command.CommandText = $"SELECT data FROM AuditCache WHERE {string.Join(" AND ", filters)}";
            command.Parameters.AddRange(parameters);

            Console.WriteLine("[LoadFromCache] SQL Command: " + command.CommandText);

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var json = reader.GetString(0);
                var item = JsonConvert.DeserializeObject<ArchiveAuditEntry>(json);
                result.Add(item);
            }

            Console.WriteLine($"[LoadFromCache] Found {result.Count} matching entries.");
            return result;
        }

        private void SaveToCache(List<ArchiveAuditEntry> values)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();
            Console.WriteLine($"[SaveToCache] Saving {values.Count} entries...");

            foreach (var value in values)
            {
                var json = JsonConvert.SerializeObject(value);
                var command = connection.CreateCommand();
                command.CommandText = "INSERT OR IGNORE INTO AuditCache (auditid, data) VALUES (@id, @data)";
                command.Parameters.AddWithValue("@id", value.AuditId);
                command.Parameters.AddWithValue("@data", json);
                command.ExecuteNonQuery();
            }

            Console.WriteLine("[SaveToCache] Save completed.");
        }

        private async Task<List<ArchiveAuditEntry>> GetAuditLogsViaBatchAsync(DateTime from, DateTime to, bool resolveFields,
            List<string>? userIds = null, List<string>? entityTypes = null, List<AuditOperation>? operations = null, List<AuditAction>? actions = null, int count = 10, string orderby = "createdon", QueryOperator entityTypeQueryOperator = QueryOperator.IS)
        {

            await EnsureAuthorizedAsync();
            var allLogs = new List<AuditValue>();
            string? nextLink = null;

            const int ChunkSize = 20;
            bool moreChunks = true;

            do
            {
                moreChunks = false;

                var filterBase = new StringBuilder();
                filterBase.Append($"createdon ge {from.ToString("yyyy-MM-ddTHH:mm:ss") + "Z"} and createdon le {to.ToString("yyyy-MM-ddTHH:mm:ss") + "Z"}");

                var userIdChunks = userIds?.Select((u, i) => new { u, i })
                                          .GroupBy(x => x.i / ChunkSize)
                                          .Select(g => g.Select(x => x.u).ToList())
                                          .ToList() ?? new List<List<string>> { new List<string>() };

                var entityTypeChunks = entityTypes?.Select((e, i) => new { e, i })
                                                  .GroupBy(x => x.i / ChunkSize)
                                                  .Select(g => g.Select(x => x.e).ToList())
                                                  .ToList() ?? new List<List<string>> { new List<string>() };

                var operationChunks = operations?.Select((a, i) => new { a, i })
                                           .GroupBy(x => x.i / ChunkSize)
                                           .Select(g => g.Select(x => x.a).ToList())
                                           .ToList() ?? new List<List<AuditOperation>> { new List<AuditOperation>() };

                var actionChunks = actions?.Select((a, i) => new { a, i })
                                           .GroupBy(x => x.i / ChunkSize)
                                           .Select(g => g.Select(x => x.a).ToList())
                                           .ToList() ?? new List<List<AuditAction>> { new List<AuditAction>() };

                foreach (var uidChunk in userIdChunks)
                {
                    foreach (var etChunk in entityTypeChunks)
                    {
                        foreach (var actChunk in actionChunks)
                        {
                            foreach (var opChunk in operationChunks)
                            {
                                var filter = new StringBuilder(filterBase.ToString());

                                if (uidChunk.Any())
                                    filter.Append(" and (" + string.Join(" or ", uidChunk.Select(u => $"_userid_value eq '{u}'")) + ")");

                                if (etChunk.Any())
                                {
                                    if (entityTypeQueryOperator == QueryOperator.IS)
                                        filter.Append(" and (" + string.Join(" or ", etChunk.Select(e => $"objecttypecode eq '{e}'")) + ")");
                                    else if (entityTypeQueryOperator == QueryOperator.NOT)
                                        filter.Append(" and (" + string.Join(" and ", etChunk.Select(e => $"objecttypecode ne '{e}'")) + ")");
                                }

                                if (opChunk.Any())
                                    filter.Append(" and (" + string.Join(" or ", opChunk.Select(a => $"operation eq {(int)a}")) + ")");

                                if (actChunk.Any())
                                    filter.Append(" and (" + string.Join(" or ", actChunk.Select(a => $"action eq {(int)a}")) + ")");


                                var requestUrl = nextLink ?? $"{_apiUrl}?$filter={Uri.EscapeDataString(filter.ToString())}&$orderby={orderby}&$top={count}";
                                Console.WriteLine($"[GetAuditLogsViaBatchAsync] Requesting URL: {requestUrl}");

                                var response = await _httpClient.GetAsync(requestUrl);
                                response.EnsureSuccessStatusCode();

                                var content = await response.Content.ReadAsStringAsync();
                                var parsed = JsonConvert.DeserializeObject<AuditRetriveModel>(content);
                                allLogs.AddRange(parsed.value);
                                nextLink = parsed.nextLink;

                                Console.WriteLine($"[GetAuditLogsViaBatchAsync] Retrieved {parsed.value.Count} logs. Total so far: {allLogs.Count}");

                                if (!string.IsNullOrEmpty(nextLink))
                                    moreChunks = true;
                            }
                        }
                    }
                }

            } while (moreChunks && allLogs.Count < count);


            var sublistChunkSize = 150;

            var decreasedList = allLogs.ToList();
            var sublists = decreasedList.GetSublist(sublistChunkSize).Select(f => f.ToList());

            List<ArchiveAuditEntry> entries = new List<ArchiveAuditEntry>();
            if (resolveFields == false)
            {
                return allLogs.Select(f => new ArchiveAuditEntry()
                {
                    AuditId = f.auditid,
                    Action = f.action.ToString(),
                    UserId = f._userid_value,
                    TimeStamp = f.createdon,
                    Operation = f.operation.ToString(),
                    EntityType = f.objecttypecode,
                    TransactionId = f.transactionid,
                    ObjectId = f._objectid_value,
                }).ToList();
            }
            foreach (var list in sublists)
            {
                var stopwatch = Stopwatch.StartNew();
                var auditDetails = await GetAuditDetailsAsync(list.Select(t => t.auditid).ToList());

                for (int i = 0; i < list.Count; i++)
                {
                    if (i == auditDetails.Count) break;

                    var typeLog = list[i];
                    var detail = auditDetails[i];

                    var entry = new ArchiveAuditEntry
                    {
                        Action = typeLog.action.ToString(),
                        Operation = typeLog.operation.ToString(),
                        AuditId = typeLog.auditid,
                        EntityType = typeLog.objecttypecode,
                        ObjectId = typeLog._objectid_value,
                        TimeStamp = typeLog.createdon,
                        TransactionId = typeLog.transactionid,
                        UserId = typeLog._userid_value
                    };

                    entry.AddModificationsFromValues(detail.AuditDetail.OldValue, detail.AuditDetail.NewValue, detail.AuditDetail.DeletedAttributes);
                    entries.Add(entry);
                }

                stopwatch.Stop();
                Console.WriteLine($"[GetAuditLogsViaBatchAsync] Processed {list.Count} details in {stopwatch.ElapsedMilliseconds}ms.");
            }

            Console.WriteLine($"[GetAuditLogsViaBatchAsync] Completed. Total entries: {entries.Count}");
            return entries;
        }
    }


}
