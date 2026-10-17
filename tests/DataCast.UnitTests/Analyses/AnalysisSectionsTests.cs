using DataCast.Application.Common.Models;
using DataCast.Domain.Entities;
using DataCast.Domain.Enums;

namespace DataCast.UnitTests.Analyses;

public class AnalysisSectionsTests
{
    [Fact]
    public void Every_task_type_belongs_to_exactly_one_section()
    {
        var listed = AnalysisSections.TaskTypes(AnalysisSection.Describe).Concat(AnalysisSections.TaskTypes(AnalysisSection.Predict)).ToList();

        Assert.Equal(Enum.GetValues<MlTaskType>().Order(), listed.Order());
        Assert.All(Enum.GetValues<MlTaskType>(), task =>
            Assert.Contains(task, AnalysisSections.TaskTypes(AnalysisSections.Of(task))));
    }

    [Theory]
    [InlineData(MlTaskType.Description, AnalysisSection.Describe)]
    [InlineData(MlTaskType.Forecasting, AnalysisSection.Predict)]
    [InlineData(MlTaskType.BinaryClassification, AnalysisSection.Predict)]
    [InlineData(MlTaskType.Regression, AnalysisSection.Predict)]
    public void The_list_filter_matches_the_section(MlTaskType task, AnalysisSection section)
    {
        var analysis = new Analysis { Question = "q", TaskType = task };

        Assert.True(AnalysisSections.In(section).Compile()(analysis));
        Assert.False(AnalysisSections.In(section == AnalysisSection.Describe ? AnalysisSection.Predict : AnalysisSection.Describe).Compile()(analysis));
    }
}
