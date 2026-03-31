using System.IO;
using System.Threading.Tasks;
using HRA.Application.DTOs;

namespace HRA.Application.Interfaces;

public interface IOcrService
{
    Task<OcrResultDto> ProcessReceiptAsync(Stream fileStream, string fileName);
}
