using DataCast.Application.Common.Models;

namespace DataCast.Application.Common.Interfaces;

public interface IDatasetProfiler
{
    DatasetProfile Profile(TabularData data, FileFormat format);
}
