using System;
using System.IO;
using Skyline.DataMiner.Automation;
using Skyline.DataMiner.Core.DataMinerSystem.Automation;
using Skyline.DataMiner.Net.Messages;

namespace CheckDataminerServicesCache
{
    /// <summary>
    /// Represents a DataMiner Automation script.
    /// </summary>
    public class Script
    {
        /// <summary>
        /// The script entry point.
        /// </summary>
        /// <param name="engine">Link with SLAutomation process.</param>
        public void Run(IEngine engine)
        {
            try
            {
                RunSafe(engine);
            }
            catch (ScriptAbortException)
            {
                throw; // Comment if it should be treated as a normal exit of the script.
            }
            catch (ScriptForceAbortException)
            {
                throw;
            }
            catch (ScriptTimeoutException)
            {
                throw;
            }
            catch (InteractiveUserDetachedException) 
            {
                throw;
            }
            catch (Exception e)
            {
                engine.ExitFail("Run|Something went wrong: " + e);
            }
        }

        private void RunSafe(IEngine engine)
        {
            var dms = engine.GetDms();

            foreach (var agent in dms.GetAgents())
            {
                string outputFilePath = GetOutputFilePath(agent.Id);
                var response = GetAgentServices(engine, agent.Id);

                if (response == null)
                {
                    engine.ExitFail("No response received from the DataMiner Agent.");
                }

                WriteServicesToCsv(outputFilePath, response.Text);
            }
        }

        private string GetOutputFilePath(int agentId)
        {
            return $@"C:\Skyline_Data\SyncInfo\CacheInfo_{agentId}.csv";
        }

        private TextMessage GetAgentServices(IEngine engine, int agentId)
        {
            var request = new GetDiagInfo
            {
                Command = "LIST_LOADED_SERVICES",
                DataMinerID = agentId,
                Module = Skyline.DataMiner.Net.Messages.Advanced.DmsModuleType.DMS
            };
            return (TextMessage)engine.SendSLNetSingleResponseMessage(request);
        }

        private void WriteServicesToCsv(string filePath, string responseText)
        {
            using (var writer = new StreamWriter(filePath))
            {
                writer.WriteLine("DMA ID,Service ID,Service Name");
                using (var reader = new StringReader(responseText))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        if (line.StartsWith("\t["))
                        {
                            var parts = line.Trim().Split('\t');
                            if (parts.Length == 3)
                            {
                                var dmaId = parts[0].Trim('[', ']');
                                var serviceId = parts[1];
                                var serviceName = parts[2];
                                writer.WriteLine($"{dmaId},{serviceId},{serviceName}");
                            }
                        }
                    }
                }
            }
        }
    }
}
