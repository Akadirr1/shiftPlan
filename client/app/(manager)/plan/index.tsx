import { useQuery } from '@tanstack/react-query';

import { api } from '@/api';
import { QueryView } from '@/components/QueryView';
import { Card, Notice, Row, Screen, Title } from '@/components/ui';

// Yöneticinin ana sayfası. Haftalık plan ekranı #18 ile gelir.
export default function ManagerHome() {
  const me = useQuery({ queryKey: ['me'], queryFn: () => api.getMe() });
  return (
    <Screen>
      <QueryView query={me}>
        {(user) => (
          <>
            <Title subtitle="Yönetici hesabıyla giriş yaptın.">Merhaba, {user.fullName}</Title>
            <Card>
              <Row label="Kod" value={user.code} />
              <Row label="Rol" value="Vardiya yöneticisi" />
            </Card>
            <Notice tone="brand">Haftalık plan bu sayfada hazırlanacak.</Notice>
          </>
        )}
      </QueryView>
    </Screen>
  );
}
