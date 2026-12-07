using System;
using System.Collections.Generic;
using System.Text;

namespace EGX.Vision.Domain.Common
{
     public class DomainException(string message) : Exception(message);
}
