using System;

namespace HyperText.Layout.Grids;

internal static class ContributionKindExtensions
{
    extension(ContributionKind kind)
    {
        // Whether the step raises the growth limit of the tracks, and not their base size.
        public bool IsForMaximum => kind switch
        {
            ContributionKind.IntrinsicMaximum or ContributionKind.MaxContentMaximum => true,
            ContributionKind.IntrinsicMinimum or
                ContributionKind.ContentMinimum or
                ContributionKind.MaxContentMinimum or
                ContributionKind.FreeSpace => false,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The step is not defined."),
        };

        // Whether the step changes tracks of this size.
        public bool AppliesTo(TrackSize size)
        {
            return kind switch
            {
                ContributionKind.IntrinsicMinimum => size.IsMinimumIntrinsic,
                ContributionKind.ContentMinimum => size.IsMinimumIntrinsic && !size.IsMinimumAutomatic,
                ContributionKind.MaxContentMinimum => size.IsMinimumMaxContent,
                ContributionKind.IntrinsicMaximum => size.IsMaximumIntrinsic,
                ContributionKind.MaxContentMaximum => size.IsMaximumMaxContent || size.IsMaximumAutomatic,
                ContributionKind.FreeSpace => true,
                _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The step is not defined."),
            };
        }

        // Whether such tracks are the first ones that grow beyond their limit.
        public bool CanExceedLimit(TrackSize size)
        {
            return kind switch
            {
                ContributionKind.IntrinsicMinimum or ContributionKind.ContentMinimum => size.IsMaximumIntrinsic,
                ContributionKind.MaxContentMinimum => size.IsMaximumMaxContent || size.IsMaximumAutomatic,
                ContributionKind.IntrinsicMaximum or ContributionKind.MaxContentMaximum or ContributionKind.FreeSpace => false,
                _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The step is not defined."),
            };
        }
    }
}
