using System;
using OmniAI.Core.Interfaces;
using OmniAI.Core.Models;

namespace OmniAI.Core.Interfaces;

/// <summary>
/// Factory interface for creating AI provider instances
/// </summary>
public interface IProviderFactory
{
    IAIProvider CreateProvider(Provider providerConfig);
}