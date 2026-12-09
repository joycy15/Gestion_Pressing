-- =====================================================================
--  03_migration_recu_signe.sql
--  Ajoute la table des clés publiques pour les reçus signés (QR code).
--  À exécuter UNE FOIS dans pgAdmin (Query Tool ouvert sur pressing_db)
--  si votre base existe déjà : rien n'est supprimé, vos données restent.
--  (Si vous recréez la base avec 01_creation_base.sql, ce script est inutile.)
-- =====================================================================

CREATE TABLE IF NOT EXISTS cle_signature (
    empreinte      VARCHAR(16)  PRIMARY KEY,
    cle_publique   TEXT         NOT NULL,
    id_utilisateur INT          REFERENCES utilisateur(id_utilisateur),
    date_creation  TIMESTAMP(0) NOT NULL DEFAULT LOCALTIMESTAMP(0)
);
