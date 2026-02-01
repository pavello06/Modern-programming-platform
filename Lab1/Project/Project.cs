using System.Threading.Tasks;

namespace Project
{
    public class Project
    {
        public int[] TwoSum(int[] nums, int target)
        {
            for (int i = 0; i < nums.Length - 1; i++)
            {
                for (int j = i + 1; j < nums.Length; j++)
                {
                    if (nums[i] + nums[j] == target)
                    {
                        return [i, j];
                    }
                }
            }
            return [];
        }

        public bool IsPalindrome121()
        {
            string original = 121.ToString();
            return new string(original.Reverse().ToArray()) == original;
        }

        public int RomanToInt(string s)
        {
            Dictionary<char, int> roman = new Dictionary<char, int>()
            {
                {'I', 1},
                {'V', 5},
                {'X', 10},
                {'L', 50},
                {'C', 100},
                {'D', 500},
                {'M', 1000},
            };
            string rs = new string(s.Reverse().ToArray());
            int num = roman[rs[0]];
            for (int i = 1; i < rs.Length; i++)
            {
                if (roman[rs[i - 1]] > roman[rs[i]])
                {
                    num -= roman[rs[i]];
                }
                else
                {
                    num += roman[rs[i]];
                }
            }
            return num;
        }

        public IList<int> GetRow(int rowIndex)
        {
            IList<int> myList = new List<int>();
            myList.Add(1);
            if (rowIndex == 0) return myList;
            myList.Add(1);
            if (rowIndex == 1) return myList;

            while (rowIndex != 1)
            {
                List<int> list = new List<int>();
                list.Add(1);
                for (int i = 0; i < myList.Count() - 1; i++)
                {
                    list.Add(myList[i] + myList[i + 1]);
                }
                list.Add(1);
                myList = list;
                rowIndex--;
            }
            return myList;
        }

        public async Task<bool?> IsPalindromeAsync(string? s)
        {
            await Task.Delay(1000);

            if (s == null) return null;

            s = s.ToLower();
            int leftIndex = 0, rightIndex = s.Length - 1;
            while (leftIndex < rightIndex)
            {
                while (leftIndex < s.Length && (s[leftIndex] < 'a' || s[leftIndex] > 'z') && (s[leftIndex] < '0' || s[leftIndex] > '9'))
                {
                    leftIndex++;
                }
                while (rightIndex >= 0 && (s[rightIndex] < 'a' || s[rightIndex] > 'z') && (s[rightIndex] < '0' || s[rightIndex] > '9'))
                {
                    rightIndex--;
                }
                if (leftIndex < s.Length && rightIndex >= 0 && s[leftIndex] != s[rightIndex])
                {
                    return false;
                }
                leftIndex++;
                rightIndex--;
            }
            return true;
        }
    }
}
