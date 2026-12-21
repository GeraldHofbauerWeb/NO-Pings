using NOPings.Core;
using Xunit;

namespace NOPings.Tests
{
    // Seb, 2026-12-21: the tab row texts still drew about twice the TGT rows' size after three fixes that compared only the
    // font size numbers. The copies sit at scale 1 under the row; the TGT row's texts carry the template's own scale.
    public class RowScaleTests
    {
        [Fact]
        public void A_number_drawn_at_half_scale_is_half_the_size_on_a_copy_at_scale_one()
        {
            Assert.Equal(12, RowTextSize.AtScale(24, 0.5, 1), 6);
        }

        [Fact]
        public void The_same_scale_keeps_the_number()
        {
            Assert.Equal(18, RowTextSize.AtScale(18, 0.8, 0.8), 6);
        }

        [Fact]
        public void A_drawn_screen_relative_size_converts_onto_the_copy()
        {
            // DrawnTgtRowSizes gives number x scale (here 24 x 0.5 = 12); our copy draws at 0.75 of its screen.
            Assert.Equal(16, RowTextSize.AtScale(12, 1, 0.75), 6);
        }

        [Theory]
        [InlineData(0, 1)]
        [InlineData(1, 0)]
        [InlineData(-1, 1)]
        [InlineData(double.NaN, 1)]
        public void An_unknown_scale_leaves_the_size(double from, double to)
        {
            Assert.Equal(20, RowTextSize.AtScale(20, from, to), 6);
        }

        [Fact]
        public void The_converted_size_still_takes_the_row_height_cap()
        {
            // 24 at half scale is 12 on the copy, under the cap of 26 / 1.2.
            double drawn = RowTextSize.AtScale(24 * 0.5, 1, 1);
            Assert.Equal(12, RowTextSize.Pick(drawn, null, 30, 26, 1.2, out RowTextSize.Source s), 6);
            Assert.Equal(RowTextSize.Source.DrawnTgtRow, s);
        }
    }
}
