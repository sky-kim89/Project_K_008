namespace Vessel.Core.Util
{
    /// <summary>
    /// 고정 용량 객체 배열. 객체는 처음에 다 만들어 두고 재사용(틱 안 할당 없음).
    /// Add()로 받은 객체는 이전 값이 남아 있으니 호출한 쪽이 전부 다시 채운다.
    /// RemoveAt은 끝의 것과 맞바꿈(순서가 바뀜).
    /// </summary>
    public sealed class Pool<T> where T : class, new()
    {
        readonly T[] items;
        int count;

        public Pool(int capacity)
        {
            items = new T[capacity];
            for (int i = 0; i < capacity; i++) items[i] = new T();
        }

        public int Count { get { return count; } }
        public int Capacity { get { return items.Length; } }
        public bool IsFull { get { return count >= items.Length; } }

        public T this[int index] { get { return items[index]; } }

        /// <summary>살아 있는 칸 하나를 늘려 그 객체를 돌려줌. 가득 차면 null.</summary>
        public T Add()
        {
            if (count >= items.Length) return null;
            return items[count++];
        }

        /// <summary>index 칸을 끝의 것과 맞바꾸고 수를 줄임.</summary>
        public void RemoveAt(int index)
        {
            int last = count - 1;
            if (index < 0 || index > last) return;
            if (index != last)
            {
                T tmp = items[index];
                items[index] = items[last];
                items[last] = tmp;
            }
            count = last;
        }

        public void Clear() { count = 0; }
    }
}
