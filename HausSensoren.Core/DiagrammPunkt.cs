using System;
using System.Collections.Generic;
using System.Text;

namespace HausSensoren.Core
{
    public record DiagrammPunkt(
        DateTimeOffset ZeitUtc,
        double Temperatur,
        double Luftfeuchtigkeit,
        double Co2
    );
}
