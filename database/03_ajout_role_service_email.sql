-- A executer une seule fois si la base a deja ete creee avec 01_creation_base.sql.
ALTER TABLE utilisateur DROP CONSTRAINT IF EXISTS ck_utilisateur_role;
ALTER TABLE utilisateur ADD CONSTRAINT ck_utilisateur_role CHECK
    (role IN ('Administrateur', 'Caissier', 'Laveur', 'Repasseur', 'Livreur', 'ServiceEmail'));

ALTER TABLE notification DROP CONSTRAINT IF EXISTS ck_notification_role;
ALTER TABLE notification ADD CONSTRAINT ck_notification_role CHECK
    (pour_role IN ('Administrateur', 'Caissier', 'Laveur', 'Repasseur', 'Livreur', 'ServiceEmail'));
