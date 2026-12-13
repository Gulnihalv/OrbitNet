namespace OrbitNet.Core.Text;

/// <summary>
/// embedding, context builder ve eval aşamalarında da kullanılacak ortak token sayım sözleşmesi.
/// </summary>
public interface ITokenCounter
{
    int CountTokens(string text); 
}
