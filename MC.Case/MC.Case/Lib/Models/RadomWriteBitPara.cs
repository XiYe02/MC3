using MC.Case.Lib.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MC.Case.Lib.Models
{
    /// <summary>
    /// 随机写bit的参数model
    /// </summary>
    public class RadomWriteBitPara
    {
        /// <summary>
        /// 首地址
        /// </summary>
        public int Addr { get; set; }

        /// <summary>
        /// 存储区
        /// </summary>
        public Areas Area { get; set; }

        /// <summary>
        /// 写入的bool
        /// </summary>
        public bool WriteBool { get; set; }
    }
}
