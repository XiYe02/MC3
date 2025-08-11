using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MC.Case.Lib.Common
{
    public enum ExecuteType
    {
        /// <summary>
        /// 不强制执行
        /// </summary>
        Normal = 0x01,

        /// <summary>
        /// 强制执行
        /// </summary>
        Force = 0x03
    }
}
