import { useQuery } from '@tanstack/react-query';

import { api } from '@/api';
import { QueryView } from '@/components/QueryView';
import { Card, Notice, Row, Screen, Title } from '@/components/ui';

// Çalışanın ana sayfası. Haftalık vardiya listesi #12 ile gelir.
export default function EmployeeHome() {
  const me = useQuery({ queryKey: ['me'], queryFn: () => api.getMe() });
  return (
    <Screen>
      <QueryView query={me}>
        {(user) => (
          <>
            <Title subtitle="Çalışan hesabıyla giriş yaptın.">Merhaba, {user.fullName}</Title>
            <Card>
              <Row label="Çalışan kodu" value={user.code} />
              <Row label="Görevler" value={user.duties.length > 0 ? user.duties.join(', ') : 'Tanımlı değil'} />
            </Card>
            <Notice tone="brand">Haftalık vardiyaların bu sayfada listelenecek.</Notice>
          </>
        )}
      </QueryView>
    </Screen>
  );
}
