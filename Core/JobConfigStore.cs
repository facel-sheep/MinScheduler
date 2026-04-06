using System.Text.Json;

namespace MinScheduler.Core
{
    public sealed class JobConfigStore
    {
        private readonly string _filePath;
        private readonly ILogger _logger;   

        public JobConfigStore(string filePath, ILogger logger)
        {
            _filePath = filePath;
            _logger = logger;
        }

        public async Task SaveAsync(IEnumerable<JobConfigDto> configs, CancellationToken cancellationToken = default)
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = true
            };

            var json = JsonSerializer.Serialize(configs,options);
            await File.WriteAllTextAsync(_filePath, json, cancellationToken);

            _logger.Info($"任务配置已保存到：{Path.GetFullPath(_filePath)}");
        }

        public async Task<List<JobConfigDto>> LoadAsync(CancellationToken cancellationToken = default)
        {
            if(!File.Exists(_filePath))
            {
                _logger.Warn("未找到任务配置文件，将使用默认任务。");
                return new List<JobConfigDto>();
            }

            var json = await File.ReadAllTextAsync(_filePath, cancellationToken);

            if(string.IsNullOrWhiteSpace(json))
            {
                _logger.Warn("任务配置文件为空，将使用默认任务。");
                return new List<JobConfigDto>();
            }

            var configs = JsonSerializer.Deserialize<List<JobConfigDto>>(json);

            return configs ?? new List<JobConfigDto>();
        }

    }
}
